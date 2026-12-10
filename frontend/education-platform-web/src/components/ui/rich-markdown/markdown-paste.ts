import { closeHistory } from '@milkdown/kit/prose/history'
import { Fragment, type Node as ProseNode, Slice } from '@milkdown/kit/prose/model'
import type { EditorView } from '@milkdown/kit/prose/view'

// Line starts and inline marks that only mean something as Markdown.
const markdownSyntax =
    /(^|\n)[ ]{0,3}(#{1,6}[ \t]|[-*+][ \t]|\d{1,9}[.)][ \t]|>)|\*\*[^*\n]+\*\*|(^|[^*\w])\*[^*\s][^*\n]*\*|(^|\W)_[^_\s][^_\n]*_|`[^`\n]+`|\[[^\]\n]+\]\([^)\n]+\)/

/** True when pasted plain text contains Markdown formatting worth converting (026 research R5). */
export function looksLikeMarkdown(text: string): boolean {
    return markdownSyntax.test(text)
}

/**
 * Pastes plain text that looks like Markdown in two steps that undo separately (026 FR-009, research
 * R5): first the characters as pasted, then their conversion to formatting. One undo right after the
 * paste leaves the pasted characters. Returns false when the text isn't Markdown, so the editor
 * pastes it as usual.
 */
export function pasteMarkdown(view: EditorView, text: string, parse: (markdown: string) => ProseNode): boolean {
    if (!looksLikeMarkdown(text)) {
        return false
    }

    const { schema } = view.state
    const lines = text.replace(/\r\n?/g, '\n').split('\n')
    const paragraphs = lines.map((line) => schema.nodes.paragraph.create(null, line ? schema.text(line) : null))
    const plain = new Slice(Fragment.from(paragraphs), 1, 1)

    const from = view.state.selection.from
    view.dispatch(view.state.tr.replaceSelection(plain).scrollIntoView())
    const to = view.state.selection.to

    const doc = parse(text)
    const formatted = new Slice(doc.content, Slice.maxOpen(doc.content).openStart, Slice.maxOpen(doc.content).openEnd)
    const tr = view.state.tr.replaceRange(from, to, formatted)
    view.dispatch(closeHistory(tr).scrollIntoView())

    return true
}
