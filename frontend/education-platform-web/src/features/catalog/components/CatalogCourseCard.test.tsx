import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it } from 'vitest'

import '../../../i18n'
import i18n from 'i18next'
import type { CatalogCourseItem } from '../types'
import { CatalogCourseCard } from './CatalogCourseCard'

// 019 FR-009, FR-010: the catalog card shows the cover above the title, or the placeholder.

function item(coverUrl: string | null): CatalogCourseItem {
    return {
        id: 'c1',
        title: 'Organic chemistry',
        excerpt: null,
        teacherDisplayName: 'Ana Popescu',
        nextSessionStartsAt: null,
        upcomingSessionCount: 0,
        coverUrl,
    }
}

function renderCard(value: CatalogCourseItem) {
    return render(<MemoryRouter><CatalogCourseCard course={value} /></MemoryRouter>)
}

describe('CatalogCourseCard', () => {
    beforeEach(async () => {
        await i18n.changeLanguage('en')
    })

    it('shows the cover and keeps the title as the link name', () => {
        const { container } = renderCard(item('/api/public/course-covers/c1/v1/card'))

        expect(container.querySelector('img')?.getAttribute('src')).toMatch(/\/api\/public\/course-covers\/c1\/v1\/card$/)
        expect(screen.getByRole('link', { name: 'Organic chemistry' })).toHaveAttribute('href', '/catalog/c1')
    })

    it('shows the placeholder without a cover', () => {
        const { container } = renderCard(item(null))

        expect(container.querySelector('img')).toBeNull()
        expect(screen.getByTestId('cover-placeholder')).toHaveTextContent('OC')
    })

    it('renders the excerpt\'s inline Markdown', () => {
        const { container } = renderCard({ ...item(null), excerpt: 'Learn **Lorem Ipsum** and *more*' })

        expect(container).not.toHaveTextContent('*')
        expect(screen.getByText('Lorem Ipsum').tagName).toBe('STRONG')
        expect(screen.getByText('more').tagName).toBe('EM')
    })
})
