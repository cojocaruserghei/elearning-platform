import type { Nodes, Root } from 'mdast'
import remarkParse from 'remark-parse'
import { unified } from 'unified'

/**
 * Markdown node types the formatted editor can't show (026 research R2, R3). The display drops or
 * flattens them too, but switching such a text to the formatted view would turn them into plain text.
 */
export const unsupportedMarkdownTypes = [
    'image',
    'imageReference',
    'html',
    'code',
    'thematicBreak',
    'table',
    'definition',
    'linkReference',
    'footnoteDefinition',
] as const

export type UnsupportedMarkdownType = (typeof unsupportedMarkdownTypes)[number]

const unsupported = new Set<string>(unsupportedMarkdownTypes)

const parser = unified().use(remarkParse)

/**
 * Lists, once each, the node types in `source` that the formatted editor can't show (026 data-model
 * EditorState.unsupported). Parses with remark, the parser the pages use to display the text.
 */
export function findUnsupportedMarkdown(source: string): UnsupportedMarkdownType[] {
    if (!source.trim()) {
        return []
    }

    const found = new Set<UnsupportedMarkdownType>()
    const visit = (node: Nodes) => {
        if (unsupported.has(node.type)) {
            found.add(node.type as UnsupportedMarkdownType)
        }

        if ('children' in node) {
            node.children.forEach((child) => visit(child as Nodes))
        }
    }

    visit(parser.parse(source) as Root)

    return [...found]
}
