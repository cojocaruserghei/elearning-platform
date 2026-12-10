import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import i18n from 'i18next'
import { afterEach, beforeAll, describe, expect, it, vi } from 'vitest'

import '../../../i18n'
import { MarkdownContent } from '../MarkdownContent'
import { createMarkdownEditor, type MarkdownEditorHandle } from './markdown-editor-core'
import RichMarkdownEditor from './RichMarkdownEditor'

// jsdom has no layout; ProseMirror asks for rectangles when it scrolls the selection into view.
beforeAll(() => {
    const rect = { x: 0, y: 0, top: 0, left: 0, right: 0, bottom: 0, width: 0, height: 0, toJSON: () => ({}) }
    const rects = Object.assign([rect], { item: () => rect }) as unknown as DOMRectList
    Range.prototype.getBoundingClientRect = () => rect as DOMRect
    Range.prototype.getClientRects = () => rects
    Element.prototype.scrollIntoView = () => {}
    HTMLDialogElement.prototype.close ??= function close(this: HTMLDialogElement) {
        this.removeAttribute('open')
    }
})

const open: MarkdownEditorHandle[] = []

afterEach(async () => {
    cleanup()
    await Promise.all(open.splice(0).map((handle) => handle.destroy()))
    document.body.innerHTML = ''
})

async function load(value: string, onMarkdown?: (markdown: string) => void) {
    const root = document.createElement('div')
    document.body.appendChild(root)
    const handle = await createMarkdownEditor({ root, value, onMarkdown })
    open.push(handle)

    return handle
}

function displayed(markdown: string) {
    return render(<MarkdownContent>{markdown}</MarkdownContent>).container.innerHTML
}

const samples = {
    headings: '# Course title\n\n## Week 1\n\n### Day 1\n\nIntro text.',
    marks: 'Some **bold**, *italic*, _underscored_ and `inline code`.',
    links: 'Read [the guide](https://example.com/guide) or [write to us](mailto:team@example.com).',
    lists: '- one\n- two\n  - nested\n- three\n\n1. first\n2. second\n\n* star bullet',
    quote: '> A quote\n> on two lines\n\nAfter the quote.',
    breaks: 'Line one  \nline two',
    mixed: '## What you learn\n\n- **Basics** of *design*\n- [Examples](https://example.com)\n\n> Practice daily.',
}

// 026 FR-003, SC-004 (research R9): what the editor saves, the pages display the same.
describe('formatted editor round trip', () => {
    it.each(Object.entries(samples))('keeps %s looking the same', async (_name, source) => {
        const handle = await load(source)
        const saved = handle.getMarkdown()

        expect(displayed(saved)).toBe(displayed(source))
    })

    it('has no images, code blocks, horizontal rules or HTML', async () => {
        const handle = await load('')
        const nodes = Object.keys(handle.editor.ctx.get(schemaKey()).nodes)

        expect(nodes).not.toContain('image')
        expect(nodes).not.toContain('code_block')
        expect(nodes).not.toContain('hr')
        expect(nodes).not.toContain('html')
    })

    it('turns content it cannot show into its text', async () => {
        const handle = await load('Text with ![a cat](https://example.com/cat.png) and <b>html</b>.\n\n```\ncode\n```')
        const saved = handle.getMarkdown()

        expect(displayed(saved)).not.toContain('<img')
        expect(saved).toContain('a cat')
        expect(saved).toContain('html')
        expect(saved).toContain('code')
    })

    it('reports each change as Markdown', async () => {
        const reported: string[] = []
        const handle = await load('Hello', (markdown) => reported.push(markdown))

        handle.editor.action((ctx) => {
            const view = ctx.get(viewKey())
            view.dispatch(view.state.tr.insertText(' world', view.state.doc.content.size - 1))
        })

        expect(reported.at(-1)?.trim()).toBe('Hello world')
    })

    it('applies toolbar formats', async () => {
        const handle = await load('Week 1')
        selectAll(handle)

        handle.toggle('bold')
        expect(handle.getMarkdown().trim()).toBe('**Week 1**')

        handle.toggle('heading')
        expect(handle.getMarkdown().trim()).toBe('## **Week 1**')

        handle.toggle('heading')
        handle.toggle('bulletList')
        expect(handle.getMarkdown().trim()).toMatch(/^[-*] \*\*Week 1\*\*$/)
    })

    it('adds and removes a link', async () => {
        const handle = await load('the guide')
        selectAll(handle)

        expect(handle.setLink('https://example.com')).toBe(true)
        expect(handle.getMarkdown().trim()).toBe('[the guide](https://example.com)')

        handle.removeLink()
        expect(handle.getMarkdown().trim()).toBe('the guide')
    })
})

// 026 FR-009, research R5: pasted Markdown becomes formatting; one undo restores the characters.
describe('pasting Markdown', () => {
    it('formats pasted Markdown and undoes to the pasted characters', async () => {
        const handle = await load('')

        expect(handle.pasteMarkdown('**Week 1**')).toBe(true)
        expect(handle.getMarkdown().trim()).toBe('**Week 1**')
        expect(handle.editor.action((ctx) => ctx.get(viewKey()).state.doc.textContent)).toBe('Week 1')

        undo(handle)

        expect(handle.editor.action((ctx) => ctx.get(viewKey()).state.doc.textContent)).toBe('**Week 1**')
    })

    it('leaves plain text to the normal paste', async () => {
        const handle = await load('')

        expect(handle.pasteMarkdown('Just words.')).toBe(false)
    })
})

// 026 FR-002, FR-004, FR-007, FR-010, FR-011 with the real editor.
describe('RichMarkdownEditor', () => {
    afterEach(async () => {
        await i18n.changeLanguage('en')
    })

    function renderEditor(value: string, onChange = vi.fn()) {
        const utils = render(
            <RichMarkdownEditor
                value={value}
                onChange={onChange}
                disabled={false}
                rows={6}
                editorId="description"
                labelId="description-label"
                describedBy="description-counter"
                invalid={false}
            />,
        )

        return { ...utils, onChange }
    }

    async function ready() {
        await waitFor(() => expect(screen.getByRole('button', { name: 'Bold' })).toBeEnabled())

        return document.querySelector<HTMLElement>('[contenteditable]')!
    }

    it('shows the nine formats as one toolbar', async () => {
        renderEditor('')
        await ready()
        const toolbar = screen.getByRole('toolbar', { name: 'Formatting' })
        const buttons = toolbar.querySelectorAll('button')

        expect([...buttons].map((button) => button.getAttribute('aria-label'))).toEqual([
            'Heading',
            'Subheading',
            'Bold',
            'Italic',
            'Bulleted list',
            'Numbered list',
            'Link',
            'Quote',
            'Inline code',
        ])
        expect([...buttons].filter((button) => button.tabIndex === 0)).toHaveLength(1)

        fireEvent.keyDown(buttons[0], { key: 'ArrowRight' })

        expect(buttons[1]).toHaveFocus()
        expect(buttons[1].tabIndex).toBe(0)
    })

    it.each([
        ['ro', 'Aldin'],
        ['ru', 'Полужирный'],
    ])('translates the toolbar in %s', async (language, bold) => {
        await i18n.changeLanguage(language)
        renderEditor('')

        expect(await screen.findByRole('button', { name: bold })).toBeInTheDocument()
    })

    it('labels the editing area and shows a placeholder', async () => {
        renderEditor('')
        const area = await ready()

        expect(area).toHaveAttribute('role', 'textbox')
        expect(area).toHaveAttribute('aria-multiline', 'true')
        expect(area).toHaveAttribute('aria-labelledby', 'description-label')
        expect(area).toHaveAttribute('aria-describedby', 'description-counter')
        expect(area.querySelector('[data-placeholder="Start writing…"]')).not.toBeNull()
    })

    it('does not report a text that is only opened', async () => {
        const { onChange } = renderEditor('Some _text_\n\n* item')
        await ready()

        expect(onChange).not.toHaveBeenCalled()
    })

    it('marks the active format and reports the change', async () => {
        const { onChange } = renderEditor('Week 1')
        const area = await ready()
        selectAllIn(area)

        fireEvent.click(screen.getByRole('button', { name: 'Bold' }))

        expect(onChange).toHaveBeenLastCalledWith('**Week 1**\n')
        expect(screen.getByRole('button', { name: 'Bold' })).toHaveAttribute('aria-pressed', 'true')
    })

    it('refuses an unsafe link address', async () => {
        const { onChange } = renderEditor('the guide')
        const area = await ready()
        selectAllIn(area)

        fireEvent.click(screen.getByRole('button', { name: 'Link' }))
        const address = await screen.findByLabelText('Web or email address')
        fireEvent.change(address, { target: { value: 'javascript:alert(1)' } })
        fireEvent.click(screen.getByRole('button', { name: 'Add link' }))

        expect(screen.getByRole('alert')).toHaveTextContent('Use a web address')
        expect(onChange).not.toHaveBeenCalled()

        fireEvent.change(address, { target: { value: 'www.example.com' } })
        fireEvent.click(screen.getByRole('button', { name: 'Add link' }))

        expect(onChange).toHaveBeenLastCalledWith('[the guide](https://www.example.com)\n')
    })

    it('replaces its text when the form resets it', async () => {
        const onChange = vi.fn()
        const { rerender } = renderEditor('Before', onChange)
        const area = await ready()

        rerender(
            <RichMarkdownEditor
                value="After *reset*"
                onChange={onChange}
                disabled={false}
                rows={6}
                editorId="description"
                labelId="description-label"
                describedBy="description-counter"
                invalid={false}
            />,
        )

        await waitFor(() => expect(area.textContent).toBe('After reset'))
        expect(onChange).not.toHaveBeenCalled()
    })
})

// Selects the editor's text the way a user would: a DOM selection ProseMirror reads back.
function selectAllIn(area: HTMLElement) {
    const text = area.querySelector('p, h1, h2, h3, li')!
    area.focus()
    document.getSelection()!.selectAllChildren(text)
    fireEvent(document, new Event('selectionchange'))
}

import { schemaCtx, editorViewCtx } from '@milkdown/kit/core'
import { undo as undoCommand } from '@milkdown/kit/prose/history'
import { TextSelection } from '@milkdown/kit/prose/state'

function schemaKey() {
    return schemaCtx
}

function viewKey() {
    return editorViewCtx
}

function selectAll(handle: MarkdownEditorHandle) {
    handle.editor.action((ctx) => {
        const view = ctx.get(editorViewCtx)
        const end = view.state.doc.content.size - 1
        view.dispatch(view.state.tr.setSelection(TextSelection.create(view.state.doc, 1, end)))
    })
}

function undo(handle: MarkdownEditorHandle) {
    handle.editor.action((ctx) => {
        const view = ctx.get(editorViewCtx)
        undoCommand(view.state, view.dispatch)
    })
}
