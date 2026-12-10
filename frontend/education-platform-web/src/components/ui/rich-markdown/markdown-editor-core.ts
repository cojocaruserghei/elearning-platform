import {
    defaultValueCtx,
    Editor,
    editorViewCtx,
    editorViewOptionsCtx,
    parserCtx,
    rootCtx,
    serializerCtx,
} from '@milkdown/kit/core'
import type { Ctx } from '@milkdown/kit/ctx'
import { history } from '@milkdown/kit/plugin/history'
import {
    codeBlockAttr,
    codeBlockKeymap,
    codeBlockSchema,
    commands as commonmarkCommands,
    createCodeBlockCommand,
    createCodeBlockInputRule,
    getCommonmarkFormat,
    hrAttr,
    hrSchema,
    htmlAttr,
    htmlSchema,
    imageAttr,
    imageSchema,
    inputRules as commonmarkInputRules,
    insertHrCommand,
    insertHrInputRule,
    insertImageCommand,
    keymap as commonmarkKeymap,
    markInputRules,
    plugins as commonmarkPlugins,
    remarkPreserveEmptyLinePlugin,
    removeLinkCommand,
    schema as commonmarkSchema,
    setLinkCommand,
    toggleBlockquoteCommand,
    toggleBulletListCommand,
    toggleEmphasisCommand,
    toggleInlineCodeCommand,
    toggleOrderedListCommand,
    toggleStrongCommand,
    turnIntoTextCommand,
    updateImageCommand,
    wrapInHeadingCommand,
} from '@milkdown/kit/preset/commonmark'
import { keymap } from '@milkdown/kit/prose/keymap'
import { Plugin, type EditorState } from '@milkdown/kit/prose/state'
import { Decoration, DecorationSet } from '@milkdown/kit/prose/view'
import { $prose, $remark, callCommand, replaceAll } from '@milkdown/kit/utils'
import type { MilkdownPlugin } from '@milkdown/kit/ctx'
import type { Nodes, Parent, RootContent } from 'mdast'

import { unsupportedMarkdownTypes } from '../../../lib/markdown/markdown-support'
import { pasteMarkdown } from './markdown-paste'

/** The formats of 026 research R2, as the toolbar offers them. */
export type MarkdownFormat =
    | 'heading'
    | 'subheading'
    | 'bold'
    | 'italic'
    | 'bulletList'
    | 'orderedList'
    | 'quote'
    | 'code'

export interface ActiveFormats {
    heading: boolean
    subheading: boolean
    bold: boolean
    italic: boolean
    bulletList: boolean
    orderedList: boolean
    quote: boolean
    code: boolean
    link: { href: string } | null
}

export const noActiveFormats: ActiveFormats = {
    heading: false,
    subheading: false,
    bold: false,
    italic: false,
    bulletList: false,
    orderedList: false,
    quote: false,
    code: false,
    link: null,
}

export interface MarkdownEditorOptions {
    root: HTMLElement
    value: string
    editable?: boolean
    attributes?: Record<string, string>
    placeholder?: string
    /** Called with the editor's Markdown after every change to the document. */
    onMarkdown?: (markdown: string) => void
    /** Called after every state change (selection included), for the toolbar. */
    onFormats?: (formats: ActiveFormats) => void
    /** Called for Ctrl/Cmd+K. */
    onLinkRequest?: () => void
}

export interface MarkdownEditorHandle {
    editor: Editor
    /** The editor's Markdown now. */
    getMarkdown: () => string
    /** Replaces the whole text, e.g. when the form resets it. */
    setMarkdown: (markdown: string) => void
    toggle: (format: MarkdownFormat) => void
    setLink: (href: string, text?: string) => boolean
    removeLink: () => void
    /** The selected text, or the text of the link under the cursor. */
    selectedText: () => string
    pasteMarkdown: (text: string) => boolean
    setEditable: (editable: boolean) => void
    focus: () => void
    destroy: () => Promise<void>
}

// 026 research R2: no images, code blocks, horizontal rules or HTML. Their schemas, input rules,
// commands and keys are left out, so nothing can create them (typing, shortcuts or pasted HTML).
const leftOut = new Set<MilkdownPlugin>(
    [
        codeBlockAttr,
        codeBlockSchema,
        hrAttr,
        hrSchema,
        imageAttr,
        imageSchema,
        htmlAttr,
        htmlSchema,
        createCodeBlockInputRule,
        insertHrInputRule,
        createCodeBlockCommand,
        insertHrCommand,
        insertImageCommand,
        updateImageCommand,
        codeBlockKeymap,
        // Would save empty paragraphs as `<br />`, which the pages drop and the editor treats as HTML.
        remarkPreserveEmptyLinePlugin,
    ].flat() as MilkdownPlugin[],
)

const supportedCommonmark = [
    commonmarkSchema,
    commonmarkInputRules,
    markInputRules,
    commonmarkCommands,
    commonmarkKeymap,
    commonmarkPlugins,
]
    .flat()
    .filter((plugin) => !leftOut.has(plugin))

const unsupported = new Set<string>(unsupportedMarkdownTypes)
const blockContainers = new Set(['root', 'blockquote', 'listItem'])

/**
 * Turns Markdown the editor can't show into its source text (026 research R3, US2 scenario 4): what
 * the user agreed to when switching such a text to the formatted view, and what happens to an image
 * line or HTML in pasted Markdown (R5).
 */
const flattenUnsupported = $remark('flattenUnsupportedMarkdown', () => () => (tree, file) => {
    const source = String(file.value ?? '')
    const sourceOf = (node: Nodes) => {
        if ('value' in node && typeof node.value === 'string' && (node.type === 'html' || node.type === 'code')) {
            return node.value
        }

        const start = node.position?.start.offset
        const end = node.position?.end.offset

        return start === undefined || end === undefined ? '' : source.slice(start, end)
    }

    const walk = (parent: Parent) => {
        parent.children = parent.children.flatMap((child): RootContent[] => {
            if (!unsupported.has(child.type)) {
                if ('children' in child) {
                    walk(child)
                }

                return [child]
            }

            const text = sourceOf(child as Nodes)

            if (!text) {
                return []
            }

            return blockContainers.has(parent.type)
                ? [{ type: 'paragraph', children: [{ type: 'text', value: text }] }]
                : [{ type: 'text', value: text }]
        }) as typeof parent.children
    }

    walk(tree as Parent)
})

function formatsOf(ctx: Ctx, state: EditorState): ActiveFormats {
    const format = getCommonmarkFormat(ctx, state)

    return {
        heading: format.headingLevel === 2,
        subheading: format.headingLevel === 3,
        bold: format.strong,
        italic: format.emphasis,
        bulletList: format.list === 'bullet',
        orderedList: format.list === 'ordered',
        quote: format.blockquote,
        code: format.inlineCode,
        link: format.link ? { href: String(format.link.href ?? '') } : null,
    }
}

/**
 * Creates the formatted editor (026 research R1, R2): Milkdown with the CommonMark formats the pages
 * display, undo history, the extra shortcuts of R2, two-step Markdown paste (R5) and change reporting.
 */
export async function createMarkdownEditor(options: MarkdownEditorOptions): Promise<MarkdownEditorHandle> {
    let editable = options.editable ?? true

    const reporter = $prose(
        (ctx) =>
            new Plugin({
                view: () => ({
                    update: (view, previous) => {
                        if (!view.state.doc.eq(previous.doc)) {
                            options.onMarkdown?.(ctx.get(serializerCtx)(view.state.doc))
                        }

                        options.onFormats?.(formatsOf(ctx, view.state))
                    },
                }),
            }),
    )

    const placeholder = $prose(
        () =>
            new Plugin({
                props: {
                    decorations: (state) => {
                        const { doc } = state
                        const only = doc.childCount === 1 ? doc.firstChild : null

                        if (!options.placeholder || !only || only.type.name !== 'paragraph' || only.content.size > 0) {
                            return null
                        }

                        return DecorationSet.create(doc, [
                            Decoration.node(0, only.nodeSize, {
                                class: 'rich-markdown-empty',
                                'data-placeholder': options.placeholder,
                            }),
                        ])
                    },
                },
            }),
    )

    const shortcuts = $prose((ctx) => {
        const run = (format: MarkdownFormat) => () => {
            toggleFormat(ctx, format)

            return true
        }

        return keymap({
            'Mod-Shift-8': run('bulletList'),
            'Mod-Shift-7': run('orderedList'),
            'Mod-Alt-2': run('heading'),
            'Mod-Alt-3': run('subheading'),
            'Mod-k': () => {
                options.onLinkRequest?.()

                return true
            },
        })
    })

    const paste = $prose(
        (ctx) =>
            new Plugin({
                props: {
                    handlePaste: (view, event) => {
                        const data = event.clipboardData

                        // HTML (word processors, web pages) goes through the schema: unknown formats are
                        // dropped and their text kept.
                        if (!data || data.types.includes('text/html')) {
                            return false
                        }

                        return pasteMarkdown(view, data.getData('text/plain'), ctx.get(parserCtx))
                    },
                },
            }),
    )

    const editor = await Editor.make()
        .config((ctx) => {
            ctx.set(rootCtx, options.root)
            ctx.set(defaultValueCtx, options.value)
            ctx.update(editorViewOptionsCtx, (previous) => ({
                ...previous,
                editable: () => editable,
                attributes: options.attributes ?? {},
            }))
        })
        .use(supportedCommonmark)
        .use(flattenUnsupported)
        .use(history)
        .use(shortcuts)
        .use(paste)
        .use(placeholder)
        .use(reporter)
        .create()

    const action = <T>(fn: (ctx: Ctx) => T): T => editor.action(fn)
    const view = () => action((ctx) => ctx.get(editorViewCtx))

    return {
        editor,
        getMarkdown: () => action((ctx) => ctx.get(serializerCtx)(ctx.get(editorViewCtx).state.doc)),
        setMarkdown: (markdown) => action(replaceAll(markdown, true)),
        toggle: (format) => action((ctx) => toggleFormat(ctx, format)),
        setLink: (href, text) => action(callCommand(setLinkCommand.key, { href, text })),
        removeLink: () => {
            action(callCommand(removeLinkCommand.key))
        },
        selectedText: () => {
            const { state } = view()
            const { from, to, empty } = state.selection

            if (!empty) {
                return state.doc.textBetween(from, to, ' ')
            }

            const link = action((ctx) => formatsOf(ctx, state).link)

            if (!link) {
                return ''
            }

            const format = action((ctx) => getCommonmarkFormat(ctx, state))

            return format.link ? state.doc.textBetween(format.link.from, format.link.to, ' ') : ''
        },
        pasteMarkdown: (text) => action((ctx) => pasteMarkdown(ctx.get(editorViewCtx), text, ctx.get(parserCtx))),
        setEditable: (value) => {
            editable = value
            view().setProps({ editable: () => editable })
        },
        focus: () => view().focus(),
        destroy: async () => {
            await editor.destroy()
        },
    }
}

function toggleFormat(ctx: Ctx, format: MarkdownFormat) {
    const state = ctx.get(editorViewCtx).state
    const active = formatsOf(ctx, state)

    switch (format) {
        case 'heading':
            return active.heading
                ? callCommand(turnIntoTextCommand.key)(ctx)
                : callCommand(wrapInHeadingCommand.key, 2)(ctx)
        case 'subheading':
            return active.subheading
                ? callCommand(turnIntoTextCommand.key)(ctx)
                : callCommand(wrapInHeadingCommand.key, 3)(ctx)
        case 'bold':
            return callCommand(toggleStrongCommand.key)(ctx)
        case 'italic':
            return callCommand(toggleEmphasisCommand.key)(ctx)
        case 'bulletList':
            return callCommand(toggleBulletListCommand.key)(ctx)
        case 'orderedList':
            return callCommand(toggleOrderedListCommand.key)(ctx)
        case 'quote':
            return callCommand(toggleBlockquoteCommand.key)(ctx)
        case 'code':
            return callCommand(toggleInlineCodeCommand.key)(ctx)
    }
}
