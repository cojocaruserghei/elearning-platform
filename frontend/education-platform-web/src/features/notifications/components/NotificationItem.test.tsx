import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import '../../../i18n'
import { liveNowApi } from '../../live-now/api/live-now-api'
import type { LiveNowResponse } from '../../live-now/types'
import { testMessage } from '../realtime/fake-hub'
import { NotificationItem } from './NotificationItem'

// 022 contracts/ui.md "Join in the list".

const sessionStarted = testMessage({
    type: 'SessionStarted',
    payload: { courseId: 'c1', courseTitle: 'Algebra', sessionId: 's1', sessionTitle: 'Week 5', classroomId: 'r1' },
})

function liveNow(sessionIds: string[]): LiveNowResponse {
    return { live: sessionIds.map(sessionId => ({ sessionId })), upcoming: [] } as unknown as LiveNowResponse
}

function renderItem(onOpen = vi.fn()) {
    const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } })

    render(
        <QueryClientProvider client={queryClient}>
            <MemoryRouter>
                <NotificationItem notification={sessionStarted} onOpen={onOpen} />
            </MemoryRouter>
        </QueryClientProvider>,
    )

    return onOpen
}

beforeEach(() => {
    vi.spyOn(liveNowApi, 'get')
})

afterEach(() => {
    vi.restoreAllMocks()
})

describe('NotificationItem, SessionStarted', () => {
    it('offers Join while the session is live, beside the item button', async () => {
        vi.mocked(liveNowApi.get).mockResolvedValue(liveNow(['s1']))
        const onOpen = renderItem()

        const join = await screen.findByRole('link', { name: 'Join Week 5' })
        expect(join).toHaveAttribute('href', '/classrooms/r1')
        expect(join.closest('button')).toBeNull()

        fireEvent.click(join)
        expect(onOpen).toHaveBeenCalledWith(sessionStarted)
    })

    it('says it can no longer be joined once live-now loaded without it', async () => {
        vi.mocked(liveNowApi.get).mockResolvedValue(liveNow([]))
        renderItem()

        expect(await screen.findByText('You can no longer join this session')).toBeInTheDocument()
        expect(screen.queryByRole('link', { name: /Join/ })).not.toBeInTheDocument()
    })

    it('shows neither while live-now is loading', () => {
        vi.mocked(liveNowApi.get).mockReturnValue(new Promise(() => undefined))
        renderItem()

        expect(screen.queryByRole('link', { name: /Join/ })).not.toBeInTheDocument()
        expect(screen.queryByText('You can no longer join this session')).not.toBeInTheDocument()
    })

    it('shows neither when live-now failed', async () => {
        vi.mocked(liveNowApi.get).mockRejectedValue(new Error('offline'))
        renderItem()
        await new Promise(resolve => setTimeout(resolve, 0))

        expect(screen.queryByRole('link', { name: /Join/ })).not.toBeInTheDocument()
        expect(screen.queryByText('You can no longer join this session')).not.toBeInTheDocument()
    })
})
