import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { act, render, screen } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import { liveNowQueryKeys } from '../../live-now/hooks/use-live-now'
import { questionsQueryKeys } from '../../questions/hooks/use-questions'
import { notificationsApi } from '../api/notifications-api'
import { notificationsQueryKeys } from '../hooks/use-unread-count'
import { FakeHub, testMessage } from './fake-hub'
import { NotificationsRealtimeProvider, useNotificationMessages, type NotificationListener } from './NotificationsRealtimeProvider'

// 022 contracts/ui.md "NotificationsRealtimeProvider", with a fake hub.

const message = testMessage

let hub: FakeHub
let beforeConnect: (() => Promise<unknown>) | null
let queryClient: QueryClient

function Listener({ onMessage }: { onMessage: NotificationListener }) {
    useNotificationMessages(onMessage)
    return <p>page</p>
}

function renderProvider(onMessage: NotificationListener = () => undefined) {
    const createHub = (connect: () => Promise<unknown>) => {
        beforeConnect = connect
        return hub
    }

    return render(
        <QueryClientProvider client={queryClient}>
            <NotificationsRealtimeProvider createHub={createHub}>
                <Listener onMessage={onMessage} />
            </NotificationsRealtimeProvider>
        </QueryClientProvider>,
    )
}

beforeEach(() => {
    hub = new FakeHub()
    beforeConnect = null
    queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } })
    vi.spyOn(notificationsApi, 'getUnreadCount').mockResolvedValue({ count: 0 })
    vi.spyOn(notificationsApi, 'getNotifications').mockResolvedValue({
        items: [], totalCount: 0, pageNumber: 1, pageSize: 20, totalPages: 0,
    })
})

afterEach(() => {
    vi.restoreAllMocks()
    vi.useRealTimers()
})

describe('NotificationsRealtimeProvider', () => {
    it('starts the connection and asks for the unread count before connecting', async () => {
        renderProvider()
        await act(async () => undefined)

        expect(hub.start).toHaveBeenCalledTimes(1)
        await beforeConnect?.()
        expect(notificationsApi.getUnreadCount).toHaveBeenCalledTimes(1)
    })

    it.each(['NotificationReceived', 'NotificationUpdated'] as const)(
        'refreshes the notifications and passes the message on for %s',
        async name => {
            const listener = vi.fn()
            const invalidate = vi.spyOn(queryClient, 'invalidateQueries')
            renderProvider(listener)
            await act(async () => undefined)

            act(() => hub.emit(name, message()))

            expect(invalidate).toHaveBeenCalledWith({ queryKey: notificationsQueryKeys.all })
            expect(listener).toHaveBeenCalledWith(message(), 'push')
        },
    )

    // 029 research R14.
    it.each(['StudentQuestion', 'QuestionAnswered', 'MaterialAdded'])('refreshes that course\'s questions for %s', async type => {
        const invalidate = vi.spyOn(queryClient, 'invalidateQueries')
        renderProvider()
        await act(async () => undefined)

        act(() => hub.emit('NotificationUpdated', message({ type, payload: { courseId: 'c1' } })))

        const refreshed = invalidate.mock.calls.some(([filters]) =>
            JSON.stringify(filters?.queryKey) === JSON.stringify(questionsQueryKeys.course('c1')))
        expect(refreshed).toBe(type !== 'MaterialAdded')
    })

    it('refreshes the notifications on NotificationsRead', async () => {
        const invalidate = vi.spyOn(queryClient, 'invalidateQueries')
        renderProvider()
        await act(async () => undefined)

        act(() => hub.emit('NotificationsRead'))

        expect(invalidate).toHaveBeenCalledWith({ queryKey: notificationsQueryKeys.all })
    })

    it('refreshes again on reconnect and offers page 1 for catch-up', async () => {
        const item = message({ id: 'n2' })
        vi.mocked(notificationsApi.getNotifications).mockResolvedValue({
            items: [item], totalCount: 1, pageNumber: 1, pageSize: 20, totalPages: 1,
        })
        const listener = vi.fn()
        const invalidate = vi.spyOn(queryClient, 'invalidateQueries')
        renderProvider(listener)
        await act(async () => undefined)

        await act(async () => hub.reconnected?.())

        expect(invalidate).toHaveBeenCalledWith({ queryKey: notificationsQueryKeys.all })
        expect(listener).toHaveBeenCalledWith(item, 'catch-up')
    })

    it('stops the connection on unmount', async () => {
        const view = renderProvider()
        await act(async () => undefined)

        view.unmount()

        expect(hub.stop).toHaveBeenCalled()
        expect(hub.handlers.size).toBe(0)
    })

    it('shows no error and retries when the connection fails', async () => {
        vi.useFakeTimers()
        hub.start.mockRejectedValueOnce(new Error('offline'))
        renderProvider()
        await act(async () => undefined)

        expect(screen.getByText('page')).toBeInTheDocument()
        expect(screen.queryByRole('alert')).not.toBeInTheDocument()

        await act(async () => {
            await vi.advanceTimersByTimeAsync(2_000)
        })

        expect(hub.start).toHaveBeenCalledTimes(2)
    })

    it('also refreshes the live-now list for a SessionStarted message', async () => {
        const invalidate = vi.spyOn(queryClient, 'invalidateQueries')
        renderProvider()
        await act(async () => undefined)

        act(() => hub.emit('NotificationReceived', message({ type: 'SessionStarted' })))

        expect(invalidate).toHaveBeenCalledWith({ queryKey: liveNowQueryKeys.all })
    })

    it('leaves the live-now list alone for other types', async () => {
        const invalidate = vi.spyOn(queryClient, 'invalidateQueries')
        renderProvider()
        await act(async () => undefined)

        act(() => hub.emit('NotificationReceived', message()))

        expect(invalidate).not.toHaveBeenCalledWith({ queryKey: liveNowQueryKeys.all })
    })
})
