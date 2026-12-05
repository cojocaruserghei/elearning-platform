import { render } from '@testing-library/react'
import { describe, expect, it } from 'vitest'

import { MarkdownContent } from './MarkdownContent'

// 007 SC-003 (research R11): Markdown never becomes executable HTML.
describe('MarkdownContent', () => {
    it('renders a script tag as nothing executable', () => {
        const { container } = render(
            <MarkdownContent>{'Hello <script>alert(1)</script> world'}</MarkdownContent>,
        )

        expect(container.querySelector('script')).toBeNull()
        expect(container.textContent).toContain('Hello')
    })

    it('drops raw HTML elements and their event handlers', () => {
        const { container } = render(
            <MarkdownContent>{'<img src=x onerror=alert(1)>\n\n<div onclick="alert(1)">x</div>'}</MarkdownContent>,
        )

        expect(container.querySelector('img')).toBeNull()
        expect(container.querySelector('div [onclick], [onerror]')).toBeNull()
        expect(container.innerHTML).not.toContain('onerror')
        expect(container.innerHTML).not.toContain('onclick')
    })

    it('shows a Markdown image as its alt text, without loading it', () => {
        const { container } = render(
            <MarkdownContent>{'![a cat](https://example.com/cat.png)'}</MarkdownContent>,
        )

        expect(container.querySelector('img')).toBeNull()
        expect(container.textContent).toContain('a cat')
    })

    it.each([
        '[click](javascript:alert(1))',
        '[click](data:text/html;base64,PHNjcmlwdD5hbGVydCgxKTwvc2NyaXB0Pg==)',
        '[click](vbscript:msgbox(1))',
    ])('gives an unsafe link no href: %s', markdown => {
        const { getByText } = render(<MarkdownContent>{markdown}</MarkdownContent>)

        expect(getByText('click')).not.toHaveAttribute('href')
    })

    it('opens a safe link in a new tab without an opener', () => {
        const { getByText } = render(
            <MarkdownContent>{'[docs](https://example.com/docs)'}</MarkdownContent>,
        )

        const link = getByText('docs')
        expect(link).toHaveAttribute('href', 'https://example.com/docs')
        expect(link).toHaveAttribute('target', '_blank')
        expect(link).toHaveAttribute('rel', 'noopener noreferrer')
    })
})
