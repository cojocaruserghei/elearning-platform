import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import '../i18n'
import i18n from 'i18next'
import { ToastProvider } from '../components/ui/Toast'
import { courseSessionsApi } from '../features/course-sessions/api/course-sessions-api'
import { liveNowApi } from '../features/live-now/api/live-now-api'
import type { LiveNowLiveItem, LiveNowResponse, LiveNowUpcomingItem } from '../features/live-now/types'
import { ApiError } from '../lib/api-client'
import { LiveNowPage } from './LiveNowPage'

// 018 US1–US3 and contracts/ui.md "LiveNowPage". Times are local, so the day groups hold in any time zone.
const NOW = new Date(2026, 11, 7, 10, 0)
const at = (day: number, hour: number, minute = 0) => new Date(2026, 11, day, hour, minute).toISOString()

const liveItem: LiveNowLiveItem = {
    sessionId: 'live-1',
    courseId: 'c1',
    courseTitle: 'Algebra I',
    sessionTitle: 'Week 3',
    startsAt: at(7, 9, 30),
    endsAt: at(7, 10, 30),
    startedAt: at(7, 9, 28),
    liveClassroomId: 'room1',
    isTeaching: true,
}

function upcoming(overrides: Partial<LiveNowUpcomingItem>): LiveNowUpcomingItem {
    return {
        sessionId: 'up-1',
        courseId: 'c1',
        courseTitle: 'Algebra I',
        sessionTitle: 'Week 4',
        startsAt: at(7, 14),
        endsAt: at(7, 15, 30),
        startWindowOpensAt: at(7, 13, 45),
        isTeaching: true,
        ...overrides,
    }
}

function response(live: LiveNowLiveItem[], next: LiveNowUpcomingItem[]): LiveNowResponse {
    return { serverNow: NOW.toISOString(), live, upcoming: next }
}

function renderPage() {
    const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } })

    render(
        <QueryClientProvider client={queryClient}>
            <ToastProvider>
                <MemoryRouter>
                    <LiveNowPage />
                </MemoryRouter>
            </ToastProvider>
        </QueryClientProvider>,
    )
}

describe('LiveNowPage', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        vi.useFakeTimers({ toFake: ['Date'] })
        vi.setSystemTime(NOW)
        await i18n.changeLanguage('en')
    })

    afterEach(() => {
        vi.useRealTimers()
    })

    describe('live section (US1)', () => {
        it('shows skeletons, then the live session with running time and Join', async () => {
            vi.spyOn(liveNowApi, 'get').mockResolvedValue(response([liveItem], []))

            renderPage()

            expect(screen.getByTestId('live-now-live-skeleton')).toBeInTheDocument()
            expect(await screen.findByText('Week 3')).toBeInTheDocument()
            expect(screen.getByRole('link', { name: 'Algebra I' })).toHaveAttribute('href', '/courses/c1')
            expect(screen.getByText('32 min')).toBeInTheDocument()
            expect(screen.getByRole('link', { name: /Join/ })).toHaveAttribute('href', '/classrooms/room1')
            expect(screen.getAllByText('Teaching').length).toBeGreaterThan(0)
        })

        it('lists two live sessions in the order the server gives', async () => {
            const second = { ...liveItem, sessionId: 'live-2', sessionTitle: 'Physics lab', liveClassroomId: 'room2' }
            vi.spyOn(liveNowApi, 'get').mockResolvedValue(response([liveItem, second], []))

            renderPage()

            const joins = await screen.findAllByRole('link', { name: /Join/ })
            expect(joins.map(link => link.getAttribute('href'))).toEqual(['/classrooms/room1', '/classrooms/room2'])
        })

        it('says nothing is live and still shows the upcoming list', async () => {
            vi.spyOn(liveNowApi, 'get').mockResolvedValue(response([], [upcoming({})]))

            renderPage()

            expect(await screen.findByText('No session is live right now')).toBeInTheDocument()
            expect(screen.getByText('Week 4')).toBeInTheDocument()
        })

        it('shows an error with Try again', async () => {
            const get = vi.spyOn(liveNowApi, 'get').mockRejectedValueOnce(new ApiError('x', 500))

            renderPage()

            expect(await screen.findByText("Your sessions couldn't be loaded.")).toBeInTheDocument()
            get.mockResolvedValue(response([liveItem], []))
            fireEvent.click(screen.getByRole('button', { name: 'Try again' }))
            expect(await screen.findByText('Week 3')).toBeInTheDocument()
        })
    })

    describe('upcoming section (US2)', () => {
        it('groups sessions by day with hours and duration', async () => {
            vi.spyOn(liveNowApi, 'get').mockResolvedValue(response([], [
                upcoming({ sessionId: 'a', sessionTitle: 'Today lesson' }),
                upcoming({ sessionId: 'b', sessionTitle: 'Tomorrow lesson', startsAt: at(8, 9), endsAt: at(8, 10), startWindowOpensAt: at(8, 8, 45) }),
            ]))

            renderPage()

            expect(await screen.findByText(/^Today ·/)).toBeInTheDocument()
            expect(screen.getByText(/^Tomorrow ·/)).toBeInTheDocument()
            expect(screen.getByText('1 h 30 min')).toBeInTheDocument()
            expect(screen.getByText('1 h')).toBeInTheDocument()
            expect(screen.getByRole('link', { name: 'See later sessions in the Schedule' })).toHaveAttribute('href', '/schedule')
        })

        it('shows Start only once the window has opened', async () => {
            vi.spyOn(liveNowApi, 'get').mockResolvedValue(response([], [
                upcoming({ sessionId: 'soon', sessionTitle: 'Soon', startsAt: at(7, 10, 10), endsAt: at(7, 11), startWindowOpensAt: at(7, 9, 55) }),
                upcoming({ sessionId: 'later', sessionTitle: 'Later' }),
            ]))

            renderPage()

            const buttons = await screen.findAllByRole('button', { name: /Start/ })
            expect(buttons).toHaveLength(1)
            expect(buttons[0]).toHaveTextContent('Soon')
        })

        it('starts the session and reloads the list', async () => {
            const item = upcoming({ startsAt: at(7, 10, 5), endsAt: at(7, 11), startWindowOpensAt: at(7, 9, 50) })
            const get = vi.spyOn(liveNowApi, 'get').mockResolvedValue(response([], [item]))
            const start = vi.spyOn(courseSessionsApi, 'startSession').mockResolvedValue(undefined)

            renderPage()

            fireEvent.click(await screen.findByRole('button', { name: /Start/ }))

            await waitFor(() => expect(start).toHaveBeenCalledWith('c1', 'up-1'))
            await waitFor(() => expect(get).toHaveBeenCalledTimes(2))
        })

        it('shows the start window message when the start is refused', async () => {
            const item = upcoming({ startsAt: at(7, 10, 5), endsAt: at(7, 11), startWindowOpensAt: at(7, 9, 50) })
            vi.spyOn(liveNowApi, 'get').mockResolvedValue(response([], [item]))
            vi.spyOn(courseSessionsApi, 'startSession').mockRejectedValue(new ApiError('x', 409, {
                detail: 'A session can be started from 15 minutes before its start time until its end time.',
            }))

            renderPage()

            fireEvent.click(await screen.findByRole('button', { name: /Start/ }))

            expect(await screen.findByText(i18n.t('sessions.errors.outsideStartWindow'))).toBeInTheDocument()
        })

        it('shows the empty state with Schedule and My courses links', async () => {
            vi.spyOn(liveNowApi, 'get').mockResolvedValue(response([], []))

            renderPage()

            expect(await screen.findByText('No sessions in the next 7 days')).toBeInTheDocument()
            expect(screen.getByRole('link', { name: 'Open the Schedule' })).toHaveAttribute('href', '/schedule')
            expect(screen.getByRole('link', { name: 'My courses' })).toHaveAttribute('href', '/courses')
        })
    })

    describe('students and teachers who also study (US3)', () => {
        it('shows Join but no Start and no Teaching badge on sessions the user attends', async () => {
            vi.spyOn(liveNowApi, 'get').mockResolvedValue(response(
                [{ ...liveItem, isTeaching: false }],
                [upcoming({ isTeaching: false, startsAt: at(7, 10, 5), endsAt: at(7, 11), startWindowOpensAt: at(7, 9, 50) })],
            ))

            renderPage()

            expect(await screen.findByRole('link', { name: /Join/ })).toBeInTheDocument()
            expect(screen.queryByRole('button', { name: /Start/ })).not.toBeInTheDocument()
            expect(screen.queryByText('Teaching')).not.toBeInTheDocument()
        })

        it('offers Start only on the taught session of a mixed list', async () => {
            vi.spyOn(liveNowApi, 'get').mockResolvedValue(response([], [
                upcoming({ sessionId: 'taught', sessionTitle: 'Taught', startsAt: at(7, 10, 5), endsAt: at(7, 11), startWindowOpensAt: at(7, 9, 50) }),
                upcoming({ sessionId: 'attended', sessionTitle: 'Attended', isTeaching: false, startsAt: at(7, 10, 5), endsAt: at(7, 11), startWindowOpensAt: at(7, 9, 50) }),
            ]))

            renderPage()

            const start = await screen.findByRole('button', { name: /Start/ })
            expect(start).toHaveTextContent('Taught')
            const attended = screen.getByText('Attended').closest('li')!
            expect(within(attended).queryByRole('button')).not.toBeInTheDocument()
        })
    })
})
