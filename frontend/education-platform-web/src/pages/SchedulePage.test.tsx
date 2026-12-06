import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render, screen, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import '../i18n'
import { scheduleApi } from '../features/schedule/api/schedule-api'
import type { MySession } from '../features/schedule/types'
import { SchedulePage } from './SchedulePage'

// Spec 010 US1–US3 on the rendered page. vite.config.ts runs the tests in Europe/Chisinau (UTC+2 in
// December); "now" is 6 December 2026, 10:00 local.

const currentUser = vi.hoisted(() => ({ roles: ['Teacher', 'Student'] as string[] }))

vi.mock('../features/auth/hooks/use-current-user', () => ({
    useCurrentUser: () => ({ data: { id: 'u1', email: 'u@example.test', displayName: 'Dana', roles: currentUser.roles } }),
}))

function session(overrides: Partial<MySession>): MySession {
    return {
        id: 's',
        courseId: 'c1',
        courseTitle: 'Chemistry',
        teacherDisplayName: 'Dana Both',
        title: 'Reactions',
        description: null,
        startsAt: '2026-12-07T08:00:00Z',
        endsAt: '2026-12-07T09:00:00Z',
        status: 'Scheduled',
        liveClassroomId: null,
        isTeaching: true,
        ...overrides,
    }
}

const pad = (hour: number) => String(hour).padStart(2, '0')

const sessions: MySession[] = [
    session({ id: 'taught' }),
    session({
        id: 'attended',
        courseId: 'c2',
        courseTitle: 'Physics',
        title: 'Motion',
        teacherDisplayName: 'Ion Teacher',
        startsAt: '2026-12-07T08:30:00Z',
        endsAt: '2026-12-07T09:30:00Z',
        isTeaching: false,
    }),
    session({
        id: 'live',
        courseId: 'c2',
        courseTitle: 'Physics',
        title: 'Live lab',
        startsAt: '2026-12-06T07:55:00Z',
        endsAt: '2026-12-06T09:00:00Z',
        status: 'Live',
        liveClassroomId: 'room-1',
        isTeaching: false,
    }),
    // Already over: hidden by the display rule.
    session({ id: 'over', title: 'Finished', startsAt: '2026-12-06T05:00:00Z', endsAt: '2026-12-06T06:00:00Z' }),
    ...[6, 8, 10, 12].map(hour =>
        session({ id: `busy-${hour}`, title: `Busy ${hour}`, startsAt: `2026-12-09T${pad(hour)}:00:00Z`, endsAt: `2026-12-09T${pad(hour)}:30:00Z` })),
]

function renderAt(url: string) {
    const client = new QueryClient({ defaultOptions: { queries: { retry: false } } })

    return render(
        <QueryClientProvider client={client}>
            <MemoryRouter initialEntries={[url]}>
                <Routes>
                    <Route path="/schedule" element={<SchedulePage />} />
                </Routes>
            </MemoryRouter>
        </QueryClientProvider>,
    )
}

describe('SchedulePage', () => {
    beforeEach(() => {
        vi.useFakeTimers({ toFake: ['Date'] })
        vi.setSystemTime(new Date('2026-12-06T08:00:00Z'))
        window.matchMedia = vi.fn().mockImplementation((query: string) => ({
            matches: false,
            media: query,
            addEventListener: vi.fn(),
            removeEventListener: vi.fn(),
        }))
        currentUser.roles = ['Teacher', 'Student']
    })

    afterEach(() => {
        vi.useRealTimers()
        vi.restoreAllMocks()
    })

    it('shows the week with overlapping, live and teaching sessions', async () => {
        const getMySessions = vi.spyOn(scheduleApi, 'getMySessions').mockResolvedValue({ sessions })

        renderAt('/schedule?view=week&date=2026-12-07')

        const taught = await screen.findByRole('button', { name: /^Chemistry: Reactions, 10:00/ })
        const attended = screen.getByRole('button', { name: /^Physics: Motion, 10:30/ })
        const live = screen.getByRole('button', { name: /^Physics: Live lab, .*Live$/ })

        expect(within(taught).getByText('Teaching')).toBeInTheDocument()
        expect(within(attended).queryByText('Teaching')).not.toBeInTheDocument()
        expect(within(live).getByText('Live')).toBeInTheDocument()
        // 017 research R3: the classroom page exists, so Join opens it.
        expect(screen.getByRole('link', { name: 'Join' })).toHaveAttribute('href', '/classrooms/room-1')
        expect(screen.queryByRole('button', { name: /Finished/ })).not.toBeInTheDocument()
        expect(screen.getByText(/Times in Europe\/Chisinau/)).toBeInTheDocument()
        // Week from Sunday 6 December for English, one day before as the request start.
        expect(getMySessions).toHaveBeenCalledWith('2026-12-04T22:00:00.000Z', '2026-12-12T22:00:00.000Z')
    })

    it('hides the Teaching label from a Teacher-only user', async () => {
        currentUser.roles = ['Teacher']
        vi.spyOn(scheduleApi, 'getMySessions').mockResolvedValue({ sessions })

        renderAt('/schedule?view=week&date=2026-12-07')

        await screen.findByRole('button', { name: /^Chemistry: Reactions/ })
        expect(screen.queryByText('Teaching')).not.toBeInTheDocument()
    })

    it('lists three sessions a day in the month view, then "+n more"', async () => {
        vi.spyOn(scheduleApi, 'getMySessions').mockResolvedValue({ sessions })

        renderAt('/schedule')

        expect(await screen.findByRole('heading', { name: 'December 2026' })).toBeInTheDocument()
        expect(await screen.findByRole('button', { name: '+1 more' })).toBeInTheDocument()
        expect(screen.getAllByRole('button', { name: /: Busy/ })).toHaveLength(3)
    })

    it('shows the empty state with a link to the courses', async () => {
        vi.spyOn(scheduleApi, 'getMySessions').mockResolvedValue({ sessions: [] })

        renderAt('/schedule?view=week&date=2026-12-07')

        expect(await screen.findByText('No sessions planned')).toBeInTheDocument()
        expect(screen.getByRole('link', { name: 'My courses' })).toHaveAttribute('href', '/courses')
    })

    it('says past sessions are not shown on a past month', async () => {
        vi.spyOn(scheduleApi, 'getMySessions').mockResolvedValue({ sessions: [] })

        renderAt('/schedule?view=month&date=2026-09-10')

        expect(await screen.findByText("Past sessions aren't shown.")).toBeInTheDocument()
    })

    it('shows an error with Retry', async () => {
        vi.spyOn(scheduleApi, 'getMySessions').mockRejectedValue(new Error('offline'))

        renderAt('/schedule?view=week&date=2026-12-07')

        expect(await screen.findByRole('alert')).toHaveTextContent("We couldn't load your schedule.")
        expect(screen.getByRole('button', { name: 'Try again' })).toBeInTheDocument()
    })
})
