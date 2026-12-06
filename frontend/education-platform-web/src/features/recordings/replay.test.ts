import { describe, expect, it } from 'vitest'

import { createLinkRefreshGuard, formatDuration, isExpiredLinkStatus, visibleMessages } from './replay'
import type { RecordingChatMessage } from './types'

function message(id: string, offsetMs: number): RecordingChatMessage {
    return { id, senderDisplayName: 'Ana', content: id, sentAt: '2026-12-06T09:00:00Z', offsetMs }
}

const messages = [message('a', 0), message('b', 5_000), message('c', 60_000)]

describe('visibleMessages', () => {
    it('shows the messages sent up to the current position', () => {
        expect(visibleMessages(messages, 5).map(item => item.id)).toEqual(['a', 'b'])
    })

    it('hides later messages again after seeking back', () => {
        expect(visibleMessages(messages, 61).map(item => item.id)).toEqual(['a', 'b', 'c'])
        expect(visibleMessages(messages, 4.9).map(item => item.id)).toEqual(['a'])
    })

    it('shows messages at offset 0 at the very start', () => {
        expect(visibleMessages(messages, 0).map(item => item.id)).toEqual(['a'])
    })
})

describe('formatDuration', () => {
    it.each([
        [0, '0:00'],
        [59, '0:59'],
        [61, '1:01'],
        [3600, '1:00:00'],
        [5406, '1:30:06'],
    ])('formats %i seconds as %s', (seconds, text) => {
        expect(formatDuration(seconds)).toBe(text)
    })
})

describe('createLinkRefreshGuard', () => {
    it('refreshes once, then stops on a second failure in a row', () => {
        const guard = createLinkRefreshGuard()

        expect(guard.onAuthFailure()).toBe('refresh')
        expect(guard.onAuthFailure()).toBe('stop')
    })

    it('refreshes again after a segment loaded with the new link', () => {
        const guard = createLinkRefreshGuard()

        expect(guard.onAuthFailure()).toBe('refresh')
        guard.onLoaded()
        expect(guard.onAuthFailure()).toBe('refresh')
    })
})

describe('isExpiredLinkStatus', () => {
    it.each([
        [401, true],
        [403, true],
        [404, false],
        [500, false],
        [undefined, false],
    ])('%s → %s', (status, expected) => {
        expect(isExpiredLinkStatus(status)).toBe(expected)
    })
})
