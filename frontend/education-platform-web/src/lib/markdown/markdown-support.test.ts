import { describe, expect, it } from 'vitest'

import { findUnsupportedMarkdown } from './markdown-support'

// 026 data-model EditorState.unsupported (research R3).
describe('findUnsupportedMarkdown', () => {
    it('finds nothing in the formats the editor shows', () => {
        const source = [
            '# Title',
            '## Heading',
            '### Subheading',
            '',
            'Some **bold**, *italic*, _also italic_, `code` and a [link](https://example.com).',
            'A second line  ',
            'after a break.',
            '',
            '- one',
            '  - nested',
            '* star bullet',
            '',
            '1. first',
            '2. second',
            '',
            '> a quote',
        ].join('\n')

        expect(findUnsupportedMarkdown(source)).toEqual([])
    })

    it('finds nothing in an empty text', () => {
        expect(findUnsupportedMarkdown('')).toEqual([])
    })

    it.each([
        ['an image', '![a cat](https://example.com/cat.png)', 'image'],
        ['an image reference', '![a cat][cat]\n\n[cat]: https://example.com/cat.png', 'imageReference'],
        ['block HTML', '<div>hello</div>', 'html'],
        ['inline HTML', 'Some <b>bold</b> text', 'html'],
        ['a fenced code block', '```js\nconst a = 1\n```', 'code'],
        ['an indented code block', 'Text\n\n    code line', 'code'],
        ['a horizontal rule', 'Above\n\n---\n\nBelow', 'thematicBreak'],
        ['a definition', '[ref]: https://example.com', 'definition'],
        ['a link reference', 'See [this][ref].\n\n[ref]: https://example.com', 'linkReference'],
    ])('finds %s', (_name, source, type) => {
        expect(findUnsupportedMarkdown(source)).toContain(type)
    })

    it('lists each type once', () => {
        expect(findUnsupportedMarkdown('![a](x.png) ![b](y.png)')).toEqual(['image'])
    })
})
