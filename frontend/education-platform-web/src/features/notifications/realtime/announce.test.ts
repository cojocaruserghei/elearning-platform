import { beforeEach, describe, expect, it, vi } from 'vitest'

import { announcementKey, CATCH_UP_MAX_AGE_MS, createAnnouncer, isKnownType, isQuietRoute, type AnnouncerDeps } from './announce'
import { testMessage } from './fake-hub'

// 022 contracts/ui.md "Announcer".

const NOW = Date.parse('2026-12-08T10:00:30Z')

let deps: AnnouncerDeps & {
    showToast: ReturnType<typeof vi.fn<AnnouncerDeps['showToast']>>
    playSound: ReturnType<typeof vi.fn<AnnouncerDeps['playSound']>>
}
let path: string
let visible: boolean

beforeEach(() => {
    path = '/'
    visible = true
    deps = {
        showToast: vi.fn<AnnouncerDeps['showToast']>(),
        playSound: vi.fn<AnnouncerDeps['playSound']>(),
        isVisible: () => visible,
        pathname: () => path,
        now: () => NOW,
    }
})

describe('createAnnouncer', () => {
    it('toasts and plays an unread push', () => {
        const announce = createAnnouncer(deps)
        const message = testMessage()

        announce(message, 'push')

        expect(deps.showToast).toHaveBeenCalledWith(message)
        expect(deps.playSound).toHaveBeenCalledWith(announcementKey(message))
    })

    it('skips read items, daily digests and repeats', () => {
        const announce = createAnnouncer(deps)

        announce(testMessage({ readAt: '2026-12-08T10:00:10Z' }), 'push')
        announce(testMessage({ id: 'd', type: 'DailyDigest' }), 'push')
        announce(testMessage(), 'push')
        announce(testMessage(), 'push')

        expect(deps.showToast).toHaveBeenCalledTimes(1)
        expect(deps.playSound).toHaveBeenCalledTimes(1)
    })

    it('announces a combined update again', () => {
        const announce = createAnnouncer(deps)

        announce(testMessage(), 'push')
        announce(testMessage({ payload: { courseId: 'c1', courseTitle: 'Algebra', count: 2, latestTitle: 'Week 2' } }), 'push')

        expect(deps.showToast).toHaveBeenCalledTimes(2)
    })

    it('plays but does not toast in a hidden tab', () => {
        visible = false
        createAnnouncer(deps)(testMessage(), 'push')

        expect(deps.showToast).not.toHaveBeenCalled()
        expect(deps.playSound).toHaveBeenCalledTimes(1)
    })

    it.each(['/classrooms/r1', '/classrooms/r1/chat', '/live-classes/r1/watch'])('does not toast on %s', route => {
        path = route
        createAnnouncer(deps)(testMessage(), 'push')

        expect(deps.showToast).not.toHaveBeenCalled()
    })

    it('catch-up announces only items under 60 seconds old', () => {
        const announce = createAnnouncer(deps)

        announce(testMessage({ id: 'old', createdAt: new Date(NOW - CATCH_UP_MAX_AGE_MS).toISOString() }), 'catch-up')
        announce(testMessage({ id: 'new', createdAt: new Date(NOW - 59_000).toISOString() }), 'catch-up')

        expect(deps.showToast).toHaveBeenCalledTimes(1)
        expect(deps.showToast.mock.calls[0][0].id).toBe('new')
    })

    it('does not toast a catch-up of an item already pushed', () => {
        const announce = createAnnouncer(deps)
        const message = testMessage({ createdAt: new Date(NOW - 5_000).toISOString() })

        announce(message, 'push')
        announce(message, 'catch-up')

        expect(deps.showToast).toHaveBeenCalledTimes(1)
    })

    it('remembers the last 100 announcements', () => {
        const announce = createAnnouncer(deps)

        for (let n = 0; n < 101; n++) {
            announce(testMessage({ id: `n${n}` }), 'push')
        }

        announce(testMessage({ id: 'n0' }), 'push')
        announce(testMessage({ id: 'n100' }), 'push')

        expect(deps.showToast).toHaveBeenCalledTimes(102)
    })
})

describe('helpers', () => {
    it('knows the routes that stay quiet', () => {
        expect(isQuietRoute('/classrooms/r1')).toBe(true)
        expect(isQuietRoute('/courses/c1')).toBe(false)
        expect(isQuietRoute('/live-classes')).toBe(false)
    })

    it('treats an unknown type as unknown, so the toast uses the generic text', () => {
        expect(isKnownType('MaterialAdded')).toBe(true)
        expect(isKnownType('SomethingNew')).toBe(false)
    })
})
