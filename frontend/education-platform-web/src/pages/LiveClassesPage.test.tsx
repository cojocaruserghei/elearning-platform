import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../i18n'
import i18n from 'i18next'
import { ToastProvider } from '../components/ui/Toast'
import { liveClassesApi } from '../features/live-classes/api/live-classes-api'
import type { LiveSession, LiveSessionsResponse } from '../features/live-classes/types'
import { ApiError } from '../lib/api-client'
import { LiveClassesPage } from './LiveClassesPage'

// 016 US2 and contracts/admin-ui.md "Live classes page".

const session: LiveSession = {
    sessionId: 's1',
    courseId: 'c1',
    courseTitle: 'Algebra I',
    sessionTitle: 'Week 3',
    teacherId: 't1',
    teacherDisplayName: 'Ana Popescu',
    scheduledStartsAt: '2026-12-06T09:00:00Z',
    scheduledEndsAt: '2026-12-06T10:00:00Z',
    startedAt: '2026-12-06T08:52:00Z',
    liveClassroomId: 'room1',
}

function page(items: LiveSession[]): LiveSessionsResponse {
    return { items, page: 1, pageSize: 20, totalCount: items.length, totalPages: items.length > 0 ? 1 : 0 }
}

function renderPage() {
    const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } })

    render(
        <QueryClientProvider client={queryClient}>
            <ToastProvider>
                <MemoryRouter>
                    <LiveClassesPage />
                </MemoryRouter>
            </ToastProvider>
        </QueryClientProvider>,
    )
}

describe('LiveClassesPage', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        await i18n.changeLanguage('en')
    })

    it('shows a loading skeleton, then the live sessions', async () => {
        vi.spyOn(liveClassesApi, 'listLiveSessions').mockResolvedValue(page([session]))

        renderPage()

        expect(screen.getAllByTestId('live-session-skeleton')).toHaveLength(3)
        expect(await screen.findByText('Algebra I')).toBeInTheDocument()
        expect(screen.getByText('Week 3')).toBeInTheDocument()
        expect(screen.getByText(/Ana Popescu/)).toBeInTheDocument()
        expect(screen.getByRole('link', { name: /Join/ })).toHaveAttribute('href', '/live-classes/room1/watch')
    })

    it('shows the empty state', async () => {
        vi.spyOn(liveClassesApi, 'listLiveSessions').mockResolvedValue(page([]))

        renderPage()

        expect(await screen.findByText('No session is live right now')).toBeInTheDocument()
    })

    it('shows "Unknown teacher" when the teacher has no name', async () => {
        vi.spyOn(liveClassesApi, 'listLiveSessions').mockResolvedValue(page([{ ...session, teacherDisplayName: null }]))

        renderPage()

        expect(await screen.findByText(/Unknown teacher/)).toBeInTheDocument()
    })

    it('shows an error with Retry', async () => {
        const list = vi.spyOn(liveClassesApi, 'listLiveSessions')
            .mockRejectedValueOnce(new ApiError('Server error', 500))
            .mockResolvedValueOnce(page([session]))

        renderPage()

        fireEvent.click(await screen.findByRole('button', { name: 'Try again' }))

        expect(await screen.findByText('Algebra I')).toBeInTheDocument()
        expect(list).toHaveBeenCalledTimes(2)
    })

    it('keeps the session when the warning is cancelled', async () => {
        vi.spyOn(liveClassesApi, 'listLiveSessions').mockResolvedValue(page([session]))
        const complete = vi.spyOn(liveClassesApi, 'completeSession')

        renderPage()

        fireEvent.click(await screen.findByRole('button', { name: /Finish/ }))
        const dialog = screen.getByRole('dialog')
        expect(within(dialog).getByText('Finish this session?')).toBeInTheDocument()
        expect(within(dialog).getByText(/Week 3 in Algebra I will end for everyone/)).toBeInTheDocument()

        fireEvent.click(within(dialog).getByRole('button', { name: 'Cancel' }))

        expect(complete).not.toHaveBeenCalled()
        expect(screen.getByText('Algebra I')).toBeInTheDocument()
    })

    it('finishes the session after the warning and refreshes the list', async () => {
        const list = vi.spyOn(liveClassesApi, 'listLiveSessions')
            .mockResolvedValueOnce(page([session]))
            .mockResolvedValue(page([]))
        const complete = vi.spyOn(liveClassesApi, 'completeSession').mockResolvedValue(undefined)

        renderPage()

        fireEvent.click(await screen.findByRole('button', { name: /Finish/ }))
        fireEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Finish session' }))

        await waitFor(() => expect(complete).toHaveBeenCalledWith('c1', 's1'))
        expect(await screen.findByText('Session finished')).toBeInTheDocument()
        expect(await screen.findByText('No session is live right now')).toBeInTheDocument()
        expect(list.mock.calls.length).toBeGreaterThanOrEqual(2)
    })

    it('says the session already ended when someone else finished it', async () => {
        vi.spyOn(liveClassesApi, 'listLiveSessions').mockResolvedValue(page([{ ...session, sessionId: 's-other' }]))
        vi.spyOn(liveClassesApi, 'completeSession').mockRejectedValue(new ApiError('Not found', 404))

        renderPage()

        fireEvent.click(await screen.findByRole('button', { name: /Finish/ }))
        fireEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Finish session' }))

        expect(await screen.findByText('This session has already ended.')).toBeInTheDocument()
    })

    it('keeps the dialog open with the message on a concurrent change', async () => {
        vi.spyOn(liveClassesApi, 'listLiveSessions').mockResolvedValue(page([{ ...session, sessionId: 's-busy' }]))
        vi.spyOn(liveClassesApi, 'completeSession').mockRejectedValue(new ApiError('Conflict', 409, {
            title: 'Session was changed by another request.',
            detail: 'The session or its course changed while this request was running, so nothing was saved. Reload and try again.',
        }))

        renderPage()

        fireEvent.click(await screen.findByRole('button', { name: /Finish/ }))
        fireEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Finish session' }))

        expect(await within(screen.getByRole('dialog')).findByRole('alert')).toHaveTextContent('The session changed while saving.')
    })
})
