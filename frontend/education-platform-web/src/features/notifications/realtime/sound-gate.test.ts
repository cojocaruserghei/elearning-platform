import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import { NOTIFICATION_SOUND_KEY } from '../hooks/use-notification-sound-setting'
import { CLASSROOM_PRESENCE_KEY } from './classroom-presence'
import { playOnce, readSoundRecord, SOUND_LOCK_NAME } from './sound-gate'

// 022 data-model.md "Sound record", research R8.

/** Web Locks that run requests one after another, as the browser does across tabs. */
function serialLocks() {
    let tail: Promise<unknown> = Promise.resolve()
    const names: string[] = []

    return {
        names,
        request<T>(name: string, callback: () => T | Promise<T>): Promise<T> {
            names.push(name)
            const run = tail.then(() => callback())
            tail = run.catch(() => undefined)
            return run
        },
    }
}

let now: number
let play: ReturnType<typeof vi.fn<() => boolean>>
let locks: ReturnType<typeof serialLocks>

function offer(id: string, extra: Parameters<typeof playOnce>[1] = {}) {
    return playOnce(id, { play, now: () => now, locks, isVisible: () => true, ...extra })
}

beforeEach(() => {
    localStorage.clear()
    now = 1_000_000
    play = vi.fn(() => true)
    locks = serialLocks()
})

afterEach(() => {
    localStorage.clear()
})

describe('playOnce', () => {
    it('plays once when two tabs offer the same id', async () => {
        const results = await Promise.all([offer('a'), offer('a')])

        expect(results.filter(Boolean)).toHaveLength(1)
        expect(play).toHaveBeenCalledTimes(1)
        expect(locks.names).toEqual([SOUND_LOCK_NAME, SOUND_LOCK_NAME])
    })

    it('holds a second id within 2 seconds and plays it after', async () => {
        await offer('a')
        now += 1_999
        expect(await offer('b')).toBe(false)

        now += 1
        expect(await offer('b')).toBe(true)
        expect(play).toHaveBeenCalledTimes(2)
        expect(readSoundRecord().recentIds).toEqual(['a', 'b'])
    })

    it('keeps the last 50 ids', async () => {
        for (let n = 0; n < 55; n++) {
            now += 2_000
            await offer(`id-${n}`)
        }

        const record = readSoundRecord()
        expect(record.recentIds).toHaveLength(50)
        expect(record.recentIds[0]).toBe('id-5')
    })

    it('is silent when the sound is off', async () => {
        localStorage.setItem(NOTIFICATION_SOUND_KEY, 'off')

        expect(await offer('a')).toBe(false)
        expect(play).not.toHaveBeenCalled()
    })

    it('is silent while a classroom stamp is under 12 seconds old, and not after', async () => {
        localStorage.setItem(CLASSROOM_PRESENCE_KEY, String(now - 11_000))
        expect(await offer('a')).toBe(false)

        localStorage.setItem(CLASSROOM_PRESENCE_KEY, String(now - 12_000))
        expect(await offer('a')).toBe(true)
    })

    it('leaves the id to another tab when this one could not play', async () => {
        play.mockReturnValueOnce(false)

        expect(await offer('a')).toBe(false)
        expect(await offer('a')).toBe(true)
    })

    it('without Web Locks, only a visible tab plays', async () => {
        expect(await offer('a', { locks: null, isVisible: () => false })).toBe(false)
        expect(await offer('a', { locks: null, isVisible: () => true })).toBe(true)
    })
})
