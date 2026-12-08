import { fireEvent, render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'

import { CourseCover } from './CourseCover'

// 019 FR-009, FR-010, contracts/ui.md "CourseCover".

describe('CourseCover', () => {
    it('shows the picture when the course has a cover', () => {
        const { container } = render(
            <CourseCover url="https://storage.test/covers/card.webp?sig=x" title="Algebra" />,
        )

        const image = container.querySelector('img')
        expect(image).toHaveAttribute('src', 'https://storage.test/covers/card.webp?sig=x')
        expect(image).toHaveAttribute('alt', '')
        expect(image).toHaveAttribute('loading', 'lazy')
        expect(screen.queryByTestId('cover-placeholder')).not.toBeInTheDocument()
    })

    it('loads the banner eagerly', () => {
        const { container } = render(<CourseCover url="https://storage.test/b.webp" title="Algebra" size="banner" />)

        expect(container.querySelector('img')).toHaveAttribute('loading', 'eager')
    })

    it('keeps a public path on the API', () => {
        const { container } = render(<CourseCover url="/api/public/course-covers/c/v/card" title="Algebra" />)

        expect(container.querySelector('img')?.getAttribute('src')).toMatch(/\/api\/public\/course-covers\/c\/v\/card$/)
    })

    it('shows the placeholder without a cover', () => {
        const { container } = render(<CourseCover url={null} title="Linear algebra" />)

        expect(container.querySelector('img')).toBeNull()
        expect(screen.getByTestId('cover-placeholder')).toHaveTextContent('LA')
    })

    it('falls back to the placeholder when the picture fails to load', () => {
        const { container } = render(<CourseCover url="https://storage.test/gone.webp" title="Geometry" />)

        fireEvent.error(container.querySelector('img')!)

        expect(container.querySelector('img')).toBeNull()
        expect(screen.getByTestId('cover-placeholder')).toHaveTextContent('G')
    })
})
