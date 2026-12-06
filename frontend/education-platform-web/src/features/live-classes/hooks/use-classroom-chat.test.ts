import { act, renderHook, waitFor } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import { ApiError } from '../../../lib/api-client'
import { liveClassesApi } from '../api/live-classes-api'
import type { ClassroomMessage, ClassroomMessagesPage } from '../types'
import { CHAT_PAGE_SIZE, CHAT_POLL_MS, mergeMessages, useClassroomChat } from './use-classroom-chat'

// 016 research R5 and contracts/classroom-watch-api.md "Chat while watching".

function message(index: number): ClassroomMessage {
    return {
        id: `m${String(index).padStart(3, '0')}`,
        senderId: 'u1',
        senderDisplayName: 'Sam',
        content: `Message ${index}`,
        sentAt: new Date(Date.UTC(2026, 11, 6, 9, 0, index)).toISOString(),
    }
}

/** A chat of `total` messages, served oldest first like the API. */
function serve(total: () => number) {
    return vi.spyOn(liveClassesApi, 'listClassroomMessages').mockImplementation(async (_id, pageNumber, pageSize) => {
        const count = total()
        const start = (pageNumber - 1) * pageSize
        const items = Array.from({ length: Math.max(0, Math.min(pageSize, count - start)) }, (_, i) => message(start + i))

        return { items, totalCount: count, pageNumber, pageSize, totalPages: Math.ceil(count / pageSize) } satisfies ClassroomMessagesPage
    })
}

describe('mergeMessages', () => {
    it('merges by id in send order', () => {
        const merged = mergeMessages([message(2), message(0)], [message(1), { ...message(2), content: 'edited' }])

        expect(merged.map(item => item.id)).toEqual(['m000', 'm001', 'm002'])
        expect(merged[2].content).toBe('edited')
    })
})

describe('useClassroomChat', () => {
    beforeEach(() => {
        vi.restoreAllMocks()
        vi.useFakeTimers({ shouldAdvanceTime: true })
    })

    afterEach(() => {
        vi.useRealTimers()
    })

    it('opens at the last page after reading the count from page 1', async () => {
        const list = serve(() => 120)

        const { result } = renderHook(() => useClassroomChat('room1', true))

        await waitFor(() => expect(result.current.status).toBe('ready'))
        expect(list.mock.calls.map(call => call[1])).toEqual([1, 3])
        expect(result.current.messages.map(item => item.id)).toEqual(
            Array.from({ length: 20 }, (_, i) => message(100 + i).id))
        expect(result.current.hasEarlier).toBe(true)
        expect(list.mock.calls.every(call => call[2] === CHAT_PAGE_SIZE)).toBe(true)
    })

    it('polls the last page and follows a new page', async () => {
        let total = 49
        const list = serve(() => total)

        const { result } = renderHook(() => useClassroomChat('room1', true))
        await waitFor(() => expect(result.current.status).toBe('ready'))

        total = 51
        await act(async () => {
            await vi.advanceTimersByTimeAsync(CHAT_POLL_MS)
        })

        await waitFor(() => expect(result.current.messages).toHaveLength(51))
        expect(list.mock.calls.map(call => call[1])).toEqual([1, 1, 2])
    })

    it('loads the previous page on request', async () => {
        serve(() => 60)

        const { result } = renderHook(() => useClassroomChat('room1', true))
        await waitFor(() => expect(result.current.status).toBe('ready'))
        expect(result.current.messages).toHaveLength(10)

        await act(async () => {
            await result.current.loadEarlier()
        })

        expect(result.current.messages).toHaveLength(60)
        expect(result.current.hasEarlier).toBe(false)
    })

    it.each([
        [404, 'ended'],
        [409, 'ended'],
        [403, 'forbidden'],
    ] as const)('stops polling on %i', async (status, expected) => {
        const list = vi.spyOn(liveClassesApi, 'listClassroomMessages').mockRejectedValue(new ApiError('Stopped', status))

        const { result } = renderHook(() => useClassroomChat('room1', true))

        await waitFor(() => expect(result.current.status).toBe(expected))
        await act(async () => {
            await vi.advanceTimersByTimeAsync(CHAT_POLL_MS * 3)
        })
        expect(list).toHaveBeenCalledTimes(1)
    })

    it('does nothing until enabled', async () => {
        const list = serve(() => 3)

        renderHook(() => useClassroomChat('room1', false))
        await act(async () => {
            await vi.advanceTimersByTimeAsync(CHAT_POLL_MS * 2)
        })

        expect(list).not.toHaveBeenCalled()
    })
})
