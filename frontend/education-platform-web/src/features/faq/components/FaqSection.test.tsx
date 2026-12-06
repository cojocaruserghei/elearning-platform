import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { fireEvent, render, screen } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../../../i18n'
import i18n from 'i18next'
import { faqApi } from '../api/faq-api'
import type { FaqItem } from '../types'
import { FaqSection } from './FaqSection'

// 012 US4 and contracts/course-content-ui.md, FAQ readers.

function item(id: string, question: string, answer: string, sortOrder: number): FaqItem {
    return { id, question, answer, sortOrder, updatedAt: '2026-12-06T09:00:00Z' }
}

function renderSection() {
    const client = new QueryClient({ defaultOptions: { queries: { retry: false } } })
    return render(
        <QueryClientProvider client={client}>
            <FaqSection courseId="c1" />
        </QueryClientProvider>,
    )
}

describe('FaqSection', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        await i18n.changeLanguage('en')
    })

    it('shows the empty state', async () => {
        vi.spyOn(faqApi, 'getFaq').mockResolvedValue({ items: [] })
        renderSection()

        expect(await screen.findByText('No questions yet')).toBeInTheDocument()
    })

    it('shows each entry as a closed accordion with the Markdown answer', async () => {
        vi.spyOn(faqApi, 'getFaq').mockResolvedValue({
            items: [
                item('a', 'Where are the slides?', 'Under **Materials**.', 0),
                item('b', 'When is the exam?', 'In week 12.', 1),
            ],
        })
        const { container } = renderSection()

        const summary = await screen.findByText('Where are the slides?')
        const details = summary.closest('details')!
        expect(details.open).toBe(false)
        expect(container.querySelectorAll('details')).toHaveLength(2)

        fireEvent.click(summary)
        expect(details.open).toBe(true)
        expect(details.querySelector('strong')).toHaveTextContent('Materials')
        expect(screen.queryByRole('button', { name: /Delete|Edit|Move/ })).toBeNull()
    })

    it('shows an error with Try again', async () => {
        const get = vi.spyOn(faqApi, 'getFaq').mockRejectedValue(new Error('offline'))
        renderSection()

        expect(await screen.findByText("We couldn't load the questions.")).toBeInTheDocument()
        fireEvent.click(screen.getByRole('button', { name: 'Try again' }))
        expect(get).toHaveBeenCalledTimes(2)
    })
})
