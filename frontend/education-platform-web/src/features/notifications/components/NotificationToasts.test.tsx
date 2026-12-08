import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { act, fireEvent, render, screen, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import '../../../i18n'
import { notificationsApi } from '../api/notifications-api'
import { FakeHub, testMessage } from '../realtime/fake-hub'
import { NotificationsRealtimeProvider } from '../realtime/NotificationsRealtimeProvider'
import * as soundGate from '../realtime/sound-gate'
import { NotificationToasts } from './NotificationToasts'

// 022 contracts/ui.md "NotificationToasts", with fake timers and a fake hub.

let hub: FakeHub

function Location() {
    const location = useLocation()
    return <p data-testid="location">{location.pathname + location.search}</p>
}

function renderToasts(path = '/') {
    const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } })

    render(
        <QueryClientProvider client={queryClient}>
            <MemoryRouter initialEntries={[path]}>
                <NotificationsRealtimeProvider createHub={() => hub}>
                    <Routes>
                        <Route path="*" element={<Location />} />
                    </Routes>
                    <NotificationToasts />
                </NotificationsRealtimeProvider>
            </MemoryRouter>
        </QueryClientProvider>,
    )
}

async function push(overrides: Parameters<typeof testMessage>[0] = {}) {
    await act(async () => {
        hub.emit('NotificationReceived', testMessage(overrides))
    })
}

function region() {
    return screen.getByRole('region', { name: 'Notifications' })
}

beforeEach(() => {
    vi.useFakeTimers({ shouldAdvanceTime: false })
    hub = new FakeHub()
    vi.spyOn(notificationsApi, 'getUnreadCount').mockResolvedValue({ count: 0 })
    vi.spyOn(notificationsApi, 'markRead').mockResolvedValue(undefined)
    vi.spyOn(soundGate, 'playOnce').mockResolvedValue(true)
})

afterEach(() => {
    vi.useRealTimers()
    vi.restoreAllMocks()
})

describe('NotificationToasts', () => {
    it('shows the icon, the title and one line of body', async () => {
        renderToasts()
        await push()

        const title = region().querySelector('button span[title]')
        expect(title).toHaveTextContent('New material in Algebra')
        expect(title?.getAttribute('title')).toContain('New material in Algebra')
        expect(region().querySelectorAll('button span[title]')).toHaveLength(2)
        expect(region().querySelector('svg')).not.toBeNull()
    })

    it('closes after 5 seconds', async () => {
        renderToasts()
        await push()
        expect(within(region()).getAllByRole('button').length).toBeGreaterThan(0)

        await act(async () => {
            vi.advanceTimersByTime(4_900)
        })
        expect(within(region()).queryAllByRole('button')).not.toHaveLength(0)

        await act(async () => {
            vi.advanceTimersByTime(200)
        })
        expect(within(region()).queryAllByRole('button')).toHaveLength(0)
    })

    it('stays while hovered and closes 5 seconds after the pointer leaves', async () => {
        renderToasts()
        await push()
        const close = within(region()).getByRole('button', { name: 'Close notification' })
        const toast = close.parentElement as HTMLElement

        fireEvent.pointerEnter(toast)
        await act(async () => {
            vi.advanceTimersByTime(10_000)
        })
        expect(within(region()).getByRole('button', { name: 'Close notification' })).toBeInTheDocument()

        fireEvent.pointerLeave(toast)
        await act(async () => {
            vi.advanceTimersByTime(4_900)
        })
        expect(within(region()).getByRole('button', { name: 'Close notification' })).toBeInTheDocument()
        await act(async () => {
            vi.advanceTimersByTime(200)
        })
        expect(within(region()).queryByRole('button', { name: 'Close notification' })).not.toBeInTheDocument()
    })

    it('stays while focused and closes 5 seconds after focus leaves', async () => {
        renderToasts()
        await push()
        const close = within(region()).getByRole('button', { name: 'Close notification' })

        act(() => close.focus())
        await act(async () => {
            vi.advanceTimersByTime(10_000)
        })
        expect(close).toBeInTheDocument()

        act(() => close.blur())
        await act(async () => {
            vi.advanceTimersByTime(5_100)
        })
        expect(within(region()).queryByRole('button', { name: 'Close notification' })).not.toBeInTheDocument()
    })

    it('shows at most 3, newest first', async () => {
        renderToasts()
        for (const n of [1, 2, 3, 4]) {
            await push({ id: `n${n}`, payload: { courseId: 'c1', courseTitle: `Course ${n}`, count: 1, latestTitle: 'x' } })
        }

        const closes = within(region()).getAllByRole('button', { name: 'Close notification' })
        expect(closes).toHaveLength(3)
        const text = region().textContent ?? ''
        expect(text.indexOf('Course 4')).toBeLessThan(text.indexOf('Course 3'))
        expect(text).not.toContain('Course 1')
    })

    it('Close leaves the notification unread', async () => {
        renderToasts()
        await push()

        fireEvent.click(within(region()).getByRole('button', { name: 'Close notification' }))

        expect(within(region()).queryByRole('button', { name: 'Close notification' })).not.toBeInTheDocument()
        expect(notificationsApi.markRead).not.toHaveBeenCalled()
    })

    it('clicking the toast marks it read and opens its target', async () => {
        renderToasts()
        await push()

        fireEvent.click(region().querySelector('button span[title]') as HTMLElement)
        await act(async () => undefined)

        expect(notificationsApi.markRead).toHaveBeenCalledWith('n1')
        expect(screen.getByTestId('location')).toHaveTextContent('/courses/c1?tab=materials')
        expect(within(region()).queryByRole('button', { name: 'Close notification' })).not.toBeInTheDocument()
    })

    it('Escape closes the focused toast', async () => {
        renderToasts()
        await push()
        const close = within(region()).getByRole('button', { name: 'Close notification' })

        act(() => close.focus())
        fireEvent.keyDown(close, { key: 'Escape' })

        expect(within(region()).queryByRole('button', { name: 'Close notification' })).not.toBeInTheDocument()
    })

    it('has a named region with a polite live region, and never takes focus', async () => {
        renderToasts()
        const before = document.activeElement
        await push()

        const live = region().querySelector('[aria-live="polite"]')
        expect(live).toHaveTextContent('New material in Algebra', { normalizeWhitespace: true })
        expect(document.activeElement).toBe(before)
    })

    it('shows nothing in a classroom', async () => {
        renderToasts('/classrooms/r1')
        await push()

        expect(within(region()).queryByRole('button', { name: 'Close notification' })).not.toBeInTheDocument()
    })

    it('Join on a session-started toast marks it read, opens the classroom and closes', async () => {
        renderToasts()
        await push({
            type: 'SessionStarted',
            payload: { courseId: 'c1', courseTitle: 'Algebra', sessionId: 's1', sessionTitle: 'Week 5', classroomId: 'r1' },
        })

        fireEvent.click(within(region()).getByRole('button', { name: 'Join Week 5' }))
        await act(async () => undefined)

        expect(notificationsApi.markRead).toHaveBeenCalledWith('n1')
        expect(screen.getByTestId('location')).toHaveTextContent('/classrooms/r1')
        expect(within(region()).queryByRole('button', { name: 'Close notification' })).not.toBeInTheDocument()
    })

    it('other types show no Join', async () => {
        renderToasts()
        await push()

        expect(within(region()).queryByRole('button', { name: /^Join/ })).not.toBeInTheDocument()
    })
})
