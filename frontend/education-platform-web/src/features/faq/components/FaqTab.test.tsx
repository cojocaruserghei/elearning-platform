import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../../../i18n'
import i18n from 'i18next'
import { ToastProvider } from '../../../components/ui/Toast'
import { ApiError } from '../../../lib/api-client'
import { faqApi } from '../api/faq-api'
import type { FaqItem } from '../types'
import { FaqTab } from './FaqTab'

// 012 US4 and contracts/course-content-ui.md, FAQ staff.

function item(id: string, question: string, sortOrder: number): FaqItem {
    return { id, question, answer: `Answer ${id}`, sortOrder, updatedAt: '2026-12-06T09:00:00Z' }
}

const three = [item('a', 'First?', 0), item('b', 'Second?', 1), item('c', 'Third?', 2)]

function renderTab(items: FaqItem[], status: 'Draft' | 'Published' | 'Archived' = 'Published', search = '') {
    vi.spyOn(faqApi, 'getFaq').mockResolvedValue({ items })
    const client = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })

    return render(
        <QueryClientProvider client={client}>
            <ToastProvider>
                <MemoryRouter initialEntries={[`/courses/c1${search}`]}>
                    <FaqTab courseId="c1" courseStatus={status} />
                </MemoryRouter>
            </ToastProvider>
        </QueryClientProvider>,
    )
}

function questions() {
    return within(screen.getByRole('list')).getAllByRole('listitem').map(li => li.querySelector('p')!.textContent)
}

describe('FaqTab', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        await i18n.changeLanguage('en')
    })

    it('focuses the entry that a link names (029)', async () => {
        renderTab(three, 'Published', '?tab=faq&item=b')

        expect((await screen.findByText('Second?')).closest('li')).toHaveFocus()
    })

    it('hides Move up on the first entry and Move down on the last', async () => {
        renderTab(three)

        await screen.findByText('First?')
        expect(screen.queryByRole('button', { name: 'Move up: First?' })).toBeNull()
        expect(screen.getByRole('button', { name: 'Move down: First?' })).toBeInTheDocument()
        expect(screen.getByRole('button', { name: 'Move up: Third?' })).toBeInTheDocument()
        expect(screen.queryByRole('button', { name: 'Move down: Third?' })).toBeNull()
    })

    it('a move sends the full new order and shows it at once', async () => {
        let resolve: () => void = () => {}
        const reorder = vi.spyOn(faqApi, 'reorder').mockReturnValue(new Promise<void>(r => { resolve = r }))
        renderTab(three)

        fireEvent.click(await screen.findByRole('button', { name: 'Move down: First?' }))

        await waitFor(() => expect(reorder).toHaveBeenCalledWith('c1', ['b', 'a', 'c']))
        expect(questions()).toEqual(['Second?', 'First?', 'Third?'])
        resolve()
    })

    it('rolls back and shows a toast when the move fails', async () => {
        vi.spyOn(faqApi, 'reorder').mockRejectedValue(new ApiError('Server error', 500, null))
        renderTab(three)

        fireEvent.click(await screen.findByRole('button', { name: 'Move up: Third?' }))

        expect(await screen.findByText("The new order couldn't be saved.")).toBeInTheDocument()
        await waitFor(() => expect(questions()).toEqual(['First?', 'Second?', 'Third?']))
    })

    it('adds a question with client checks first', async () => {
        const add = vi.spyOn(faqApi, 'addItem').mockResolvedValue(item('d', 'New?', 3))
        renderTab([])

        fireEvent.click(await screen.findByRole('button', { name: 'Add question' }))
        const form = screen.getByRole('form', { name: 'New question' })
        fireEvent.click(within(form).getByRole('button', { name: 'Save' }))

        expect(await within(form).findByText('Enter a question.')).toBeInTheDocument()
        expect(add).not.toHaveBeenCalled()

        fireEvent.change(within(form).getByLabelText('Question'), { target: { value: '  New?  ' } })
        fireEvent.change(within(form).getByRole('textbox', { name: 'Answer' }), { target: { value: 'Yes.' } })
        fireEvent.click(within(form).getByRole('button', { name: 'Save' }))

        await waitFor(() => expect(add).toHaveBeenCalledWith('c1', { question: 'New?', answer: 'Yes.' }))
        expect(await screen.findByText('Question added.')).toBeInTheDocument()
    })

    it('disables Add at 100 entries with a hint', async () => {
        renderTab(Array.from({ length: 100 }, (_, i) => item(`i${i}`, `Q${i}?`, i)))

        expect(await screen.findByRole('button', { name: 'Add question' })).toBeDisabled()
        expect(screen.getByText('A course can have at most 100 questions.')).toBeInTheDocument()
    })

    it('deletes after confirmation', async () => {
        const remove = vi.spyOn(faqApi, 'deleteItem').mockResolvedValue()
        renderTab(three)

        fireEvent.click(await screen.findByRole('button', { name: 'Delete: Second?' }))
        const dialog = screen.getByRole('dialog')
        fireEvent.click(within(dialog).getByRole('button', { name: 'Delete' }))

        await waitFor(() => expect(remove).toHaveBeenCalledWith('c1', 'b'))
    })

    it('hides every change action on an archived course', async () => {
        renderTab(three, 'Archived')

        expect(await screen.findByText(/This course is archived/)).toBeInTheDocument()
        expect(screen.queryByRole('button', { name: /Add question|Edit|Delete|Move/ })).toBeNull()
    })
})
