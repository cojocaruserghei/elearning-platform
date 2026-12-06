import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../../../i18n'
import { ToastProvider } from '../../../components/ui/Toast'
import i18n from 'i18next'
import { recordingsApi } from '../api/recordings-api'
import type { CourseRecordingsResponse, RecordingListItem } from '../types'
import { RecordingsSection } from './RecordingsSection'

const viewer = vi.hoisted(() => ({ roles: ['Student'] as string[] }))

vi.mock('../../auth/hooks/use-current-user', () => ({
    useCurrentUser: () => ({ data: { id: 'u1', email: 'u@example.test', displayName: 'Dana', roles: viewer.roles } }),
}))

// 013 US2 and contracts/recordings-ui.md, the course's Recordings section.

function recording(overrides: Partial<RecordingListItem>): RecordingListItem {
    return {
        id: 'r1',
        sessionId: 's1',
        sessionTitle: 'Week 3: Acids',
        status: 'Ready',
        startedAt: '2026-12-06T09:00:04Z',
        endedAt: '2026-12-06T10:30:10Z',
        durationSeconds: 5406,
        ...overrides,
    }
}

function renderSection(response: CourseRecordingsResponse | Error) {
    const spy = vi.spyOn(recordingsApi, 'getCourseRecordings')
    if (response instanceof Error) {
        spy.mockRejectedValue(response)
    } else {
        spy.mockResolvedValue(response)
    }

    const client = new QueryClient({ defaultOptions: { queries: { retry: false } } })

    return render(
        <QueryClientProvider client={client}>
            <ToastProvider>
                <MemoryRouter>
                    <RecordingsSection courseId="c1" />
                </MemoryRouter>
            </ToastProvider>
        </QueryClientProvider>,
    )
}

describe('RecordingsSection', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        viewer.roles = ['Student']
        await i18n.changeLanguage('en')
    })

    it('shows the empty state', async () => {
        renderSection({ recordings: [] })

        expect(await screen.findByText('No recordings yet.')).toBeInTheDocument()
    })

    it('links Ready recordings to the player with their duration', async () => {
        renderSection({ recordings: [recording({})] })

        const link = await screen.findByRole('link', { name: 'Watch: Week 3: Acids' })
        expect(link).toHaveAttribute('href', '/recordings/r1')
        expect(screen.getByText(/1:30:06/)).toBeInTheDocument()
    })

    it('explains recordings that are not ready, without links or a failure reason', async () => {
        renderSection({
            recordings: [
                recording({ id: 'a', sessionTitle: 'Live now', status: 'Recording', endedAt: null, durationSeconds: null }),
                recording({ id: 'b', sessionTitle: 'Just ended', status: 'Processing', endedAt: null, durationSeconds: null }),
                recording({ id: 'c', sessionTitle: 'Broken', status: 'Failed' }),
            ],
        })

        expect(await screen.findByText('Recording in progress')).toBeInTheDocument()
        expect(screen.getByText("Processing. We'll notify you when it's ready.")).toBeInTheDocument()
        expect(screen.getByText('Recording failed')).toBeInTheDocument()
        expect(screen.queryByRole('link')).toBeNull()
    })

    it('shows an inline error with a retry', async () => {
        renderSection(new Error('down'))

        expect(await screen.findByText("We couldn't load the recordings.")).toBeInTheDocument()
        expect(screen.getByRole('button', { name: 'Try again' })).toBeInTheDocument()
    })

    it('offers Delete only to Admins, on Ready and Failed recordings', async () => {
        const recordings = [
            recording({ id: 'a', sessionTitle: 'Live now', status: 'Recording', endedAt: null, durationSeconds: null }),
            recording({ id: 'b', sessionTitle: 'Done', status: 'Ready' }),
            recording({ id: 'c', sessionTitle: 'Broken', status: 'Failed' }),
        ]
        const { unmount } = renderSection({ recordings })
        expect(await screen.findByText('Live now')).toBeInTheDocument()
        expect(screen.queryByRole('button', { name: /^Delete/ })).toBeNull()
        unmount()

        viewer.roles = ['Admin']
        renderSection({ recordings })
        expect(await screen.findByRole('button', { name: 'Delete: Done' })).toBeInTheDocument()
        expect(screen.getByRole('button', { name: 'Delete: Broken' })).toBeInTheDocument()
        expect(screen.queryByRole('button', { name: 'Delete: Live now' })).toBeNull()
    })

    it('deletes after confirmation', async () => {
        viewer.roles = ['Admin']
        const remove = vi.spyOn(recordingsApi, 'deleteRecording').mockResolvedValue(undefined)
        renderSection({ recordings: [recording({})] })

        fireEvent.click(await screen.findByRole('button', { name: 'Delete: Week 3: Acids' }))
        expect(screen.getByText('Delete this recording?')).toBeInTheDocument()
        expect(remove).not.toHaveBeenCalled()

        fireEvent.click(screen.getByRole('button', { name: 'Delete' }))

        await waitFor(() => expect(remove).toHaveBeenCalledWith('r1'))
        expect(await screen.findByText('Recording of Week 3: Acids deleted.')).toBeInTheDocument()
    })
})
