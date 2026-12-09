import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it } from 'vitest'

import '../../../i18n'
import i18n from 'i18next'
import { ToastProvider } from '../../../components/ui/Toast'
import type { Course } from '../types'
import { CourseCard } from './CourseCard'

// 019 FR-009, FR-010: the course card shows the cover above the title, or the placeholder.

function course(coverUrl: string | null): Course {
    return {
        id: 'c1',
        title: 'World history',
        description: null,
        teacherId: 't1',
        status: 'Draft',
        createdAt: '2026-12-01T10:00:00Z',
        updatedAt: '2026-12-01T10:00:00Z',
        coverUrl,
    }
}

function renderCard(value: Course) {
    const client = new QueryClient()

    return render(
        <QueryClientProvider client={client}>
            <ToastProvider>
                <MemoryRouter><CourseCard course={value} viewer={{ id: 't1', isAdmin: false }} /></MemoryRouter>
            </ToastProvider>
        </QueryClientProvider>,
    )
}

describe('CourseCard', () => {
    beforeEach(async () => {
        await i18n.changeLanguage('en')
    })

    it('shows a Draft course cover from its signed link', () => {
        const { container } = renderCard(course('https://storage.test/card.webp?sig=x'))

        expect(container.querySelector('img')).toHaveAttribute('src', 'https://storage.test/card.webp?sig=x')
        expect(screen.getByRole('link', { name: 'World history' })).toHaveAttribute('href', '/courses/c1')
    })

    it('shows the placeholder without a cover', () => {
        const { container } = renderCard(course(null))

        expect(container.querySelector('img')).toBeNull()
        expect(screen.getByTestId('cover-placeholder')).toHaveTextContent('WH')
    })

    it('shows the description as inline Markdown, links flattened to text', () => {
        const { container } = renderCard({
            ...course(null),
            description: '## Intro\n\nLearn **Lorem Ipsum** and [more](https://example.test).',
        })

        expect(container).not.toHaveTextContent('**')
        expect(container).not.toHaveTextContent('##')
        expect(screen.getByText('Lorem Ipsum').tagName).toBe('STRONG')
        expect(screen.queryByRole('link', { name: 'more' })).toBeNull()
        expect(screen.queryByRole('heading', { name: 'Intro' })).toBeNull()
    })
})
