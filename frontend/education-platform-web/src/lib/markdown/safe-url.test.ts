import { describe, expect, it } from 'vitest'

import { normalizeLinkInput, safeUrl } from './safe-url'

// 026 research R6: one rule for what may be a link, on the page and in the editor.
describe('safeUrl', () => {
    it.each(['https://example.com/a?b=c', 'http://example.com', 'mailto:someone@example.com', '/courses/1', '#faq'])(
        'keeps %s',
        (url) => {
            expect(safeUrl(url)).toBe(url)
        },
    )

    it.each(['javascript:alert(1)', 'JaVaScRiPt:alert(1)', 'data:text/html,<b>x</b>', 'vbscript:msgbox(1)'])(
        'refuses %s',
        (url) => {
            expect(safeUrl(url)).toBe('')
        },
    )
})

describe('normalizeLinkInput', () => {
    it.each([
        ['https://example.com', 'https://example.com'],
        ['  http://example.com/page  ', 'http://example.com/page'],
        ['mailto:someone@example.com', 'mailto:someone@example.com'],
        ['www.example.com', 'https://www.example.com'],
        ['WWW.example.com/x', 'https://WWW.example.com/x'],
        ['someone@example.com', 'mailto:someone@example.com'],
    ])('accepts %s as %s', (input, expected) => {
        expect(normalizeLinkInput(input)).toBe(expected)
    })

    it.each(['', '   ', 'javascript:alert(1)', 'data:text/html,x', 'ftp://example.com', 'example', '/relative', 'https://'])(
        'refuses %s',
        (input) => {
            expect(normalizeLinkInput(input)).toBeNull()
        },
    )
})
