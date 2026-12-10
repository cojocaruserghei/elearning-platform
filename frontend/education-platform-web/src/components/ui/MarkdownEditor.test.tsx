import { act, fireEvent, render, screen } from '@testing-library/react'
import i18n from 'i18next'
import { useState } from 'react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import '../../i18n'
import { MarkdownEditor } from './MarkdownEditor'
import type { RichMarkdownEditorProps } from './rich-markdown/RichMarkdownEditor'

// A stand-in for the lazy formatted editor (026 research R9): a textbox that reports what is typed.
const loads: RichMarkdownEditorProps[] = []

vi.mock('./rich-markdown/RichMarkdownEditor', () => ({
    default: (props: RichMarkdownEditorProps) => {
        loads.push(props)

        return (
            <div>
                <div role="toolbar" aria-label="toolbar-stand-in" />
                <div
                    role="textbox"
                    aria-multiline="true"
                    aria-labelledby={props.labelId}
                    aria-describedby={props.describedBy}
                    data-testid="formatted"
                    data-value={props.value}
                    onInput={(event) => props.onChange((event.target as HTMLElement).textContent ?? '')}
                    contentEditable
                    suppressContentEditableWarning
                />
            </div>
        )
    },
}))

function Harness({ initial = '', limit = 50, error }: { initial?: string; limit?: number; error?: string }) {
    const [value, setValue] = useState(initial)

    return (
        <form data-testid="outer" onSubmit={outerSubmit}>
            <MarkdownEditor label="Description" value={value} onChange={setValue} limit={limit} error={error} />
            <output data-testid="value">{value}</output>
        </form>
    )
}

const outerSubmit = vi.fn((event: { preventDefault: () => void }) => event.preventDefault())

beforeEach(async () => {
    // jsdom's <dialog> has no close(); ConfirmDialog calls it.
    HTMLDialogElement.prototype.close ??= function close(this: HTMLDialogElement) {
        this.removeAttribute('open')
    }
    loads.length = 0
    outerSubmit.mockClear()
    await i18n.changeLanguage('en')
})

afterEach(async () => {
    await i18n.changeLanguage('en')
})

async function formatted() {
    return screen.findByTestId('formatted')
}

function type(element: HTMLElement, text: string) {
    element.textContent = text
    fireEvent.input(element)
}

// 026 US1, FR-001, FR-006, FR-010, FR-011.
describe('MarkdownEditor', () => {
    it('opens in the formatted view', async () => {
        render(<Harness initial="Some **bold** text" />)

        expect(await formatted()).toHaveAttribute('data-value', 'Some **bold** text')
        expect(screen.getByRole('button', { name: 'Formatted' })).toHaveAttribute('aria-pressed', 'true')
        expect(screen.getByRole('button', { name: 'Markdown' })).toHaveAttribute('aria-pressed', 'false')
        expect(screen.getByText('Formatting is saved as Markdown.')).toBeInTheDocument()
    })

    it.each([
        ['ro', 'Formatat'],
        ['ru', 'С форматированием'],
    ])('names the views in %s', async (language, name) => {
        await i18n.changeLanguage(language)
        render(<Harness />)

        expect(await screen.findByRole('button', { name })).toBeInTheDocument()
        expect(screen.getByRole('button', { name: 'Markdown' })).toBeInTheDocument()
    })

    it('counts the Markdown and turns red over the limit', async () => {
        render(<Harness limit={10} />)
        type(await formatted(), '**Week 1**')

        expect(screen.getByText('10 / 10')).not.toHaveClass('text-red-600')

        type(await formatted(), '**Week 12**')

        expect(screen.getByText('11 / 10')).toHaveClass('text-red-600')
    })

    it('links the label, counter and error to the editing area', async () => {
        render(<Harness initial="x" error="Too long." />)
        const area = await formatted()
        const label = screen.getByText('Description')
        const counter = screen.getByText('1 / 50')
        const error = screen.getByText('Too long.')

        expect(area).toHaveAttribute('aria-labelledby', label.id)
        expect(area.getAttribute('aria-describedby')?.split(' ')).toEqual(expect.arrayContaining([counter.id, error.id]))
    })
})

// 026 US2, FR-004, FR-005 (data-model EditorState.view, EditorState.unsupported).
describe('MarkdownEditor with content it cannot show', () => {
    const withImage = 'Intro\n\n![diagram](https://example.com/d.png)'

    it('opens in the Markdown view with a note', () => {
        render(<Harness initial={withImage} />)

        expect(screen.getByRole('button', { name: 'Markdown' })).toHaveAttribute('aria-pressed', 'true')
        expect(screen.getByRole('textbox', { name: 'Description' })).toHaveValue(withImage)
        expect(screen.getByText(/contains formatting the editor can't show/)).toBeInTheDocument()
        expect(screen.queryByTestId('formatted')).toBeNull()
    })

    it('keeps the Markdown view when the warning is cancelled', () => {
        render(<Harness initial={withImage} />)
        fireEvent.click(screen.getByRole('button', { name: 'Formatted' }))

        expect(screen.getByText(/turns images, tables and HTML/)).toBeInTheDocument()

        fireEvent.click(screen.getByRole('button', { name: 'Cancel' }))

        expect(screen.getByRole('button', { name: 'Markdown' })).toHaveAttribute('aria-pressed', 'true')
        expect(screen.getByTestId('value')).toHaveTextContent('diagram')
        expect(outerSubmit).not.toHaveBeenCalled()
    })

    it('switches and converts when the user continues, without submitting the form', async () => {
        render(<Harness initial={withImage} />)
        fireEvent.click(screen.getByRole('button', { name: 'Formatted' }))
        fireEvent.click(screen.getByRole('button', { name: 'Continue' }))

        expect(await formatted()).toBeInTheDocument()
        expect(loads.at(-1)?.convert).toBe(true)
        expect(outerSubmit).not.toHaveBeenCalled()
    })

    it('never changes a supported text that is only opened', async () => {
        const onChange = vi.fn()
        render(<MarkdownEditor label="Description" value="Some _text_" onChange={onChange} limit={50} />)
        await formatted()

        expect(onChange).not.toHaveBeenCalled()
        expect(loads.at(-1)?.convert).toBe(false)
    })
})

// 026 US4, FR-008.
describe('switching views', () => {
    it('keeps the text both ways', async () => {
        render(<Harness initial="Start" />)
        type(await formatted(), 'Edited **here**')

        fireEvent.click(screen.getByRole('button', { name: 'Markdown' }))

        expect(screen.getByRole('textbox', { name: 'Description' })).toHaveValue('Edited **here**')

        fireEvent.change(screen.getByRole('textbox', { name: 'Description' }), { target: { value: 'Typed as *Markdown*' } })
        fireEvent.click(screen.getByRole('button', { name: 'Formatted' }))

        expect(await formatted()).toHaveAttribute('data-value', 'Typed as *Markdown*')
        expect(screen.getByTestId('value')).toHaveTextContent('Typed as *Markdown*')
    })

    it('is operated with the keyboard', async () => {
        render(<Harness initial="Start" />)
        await formatted()
        const markdown = screen.getByRole('button', { name: 'Markdown' })

        markdown.focus()
        await act(async () => {
            fireEvent.keyDown(markdown, { key: 'Enter' })
            fireEvent.click(markdown)
        })

        expect(markdown).toHaveAttribute('aria-pressed', 'true')
        expect(markdown.tagName).toBe('BUTTON')
    })
})
