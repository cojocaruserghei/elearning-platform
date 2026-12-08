import { isNotificationSoundOn } from '../hooks/use-notification-sound-setting'
import { isClassroomOpen } from './classroom-presence'
import { playChime } from './notification-sound'

/**
 * 022 research R8, data-model.md "Sound record": one chime per notification across every tab of the
 * browser, and at most one every 2 seconds. Tabs take the Web Lock below in turn, so only the first tab
 * offering an id plays it. Without Web Locks, only a visible tab plays.
 */
export const SOUND_LOCK_NAME = 'edu-notification-sound'
export const SOUND_RECORD_KEY = 'edu-notification-sound-record'
export const SOUND_MIN_GAP_MS = 2_000
export const SOUND_RECENT_IDS = 50

export interface SoundRecord {
    lastPlayedAt: number
    recentIds: string[]
}

interface LockManagerLike {
    request<T>(name: string, callback: () => T | Promise<T>): Promise<T>
}

export interface SoundGateDeps {
    play: () => boolean
    now: () => number
    locks: LockManagerLike | null
    isVisible: () => boolean
}

const defaultDeps = (): SoundGateDeps => ({
    play: playChime,
    now: Date.now,
    locks: typeof navigator !== 'undefined' && 'locks' in navigator
        ? (navigator.locks as unknown as LockManagerLike)
        : null,
    isVisible: () => document.visibilityState === 'visible',
})

export function readSoundRecord(): SoundRecord {
    try {
        const parsed = JSON.parse(localStorage.getItem(SOUND_RECORD_KEY) ?? 'null') as Partial<SoundRecord> | null

        return {
            lastPlayedAt: typeof parsed?.lastPlayedAt === 'number' ? parsed.lastPlayedAt : 0,
            recentIds: Array.isArray(parsed?.recentIds) ? parsed.recentIds.filter(id => typeof id === 'string') : [],
        }
    } catch {
        return { lastPlayedAt: 0, recentIds: [] }
    }
}

function writeSoundRecord(record: SoundRecord): void {
    try {
        localStorage.setItem(SOUND_RECORD_KEY, JSON.stringify(record))
    } catch {
        // Without storage each tab decides alone; the lock still orders them.
    }
}

/** Plays the chime for `id` unless the rules above say no. Resolves to whether it played. */
export async function playOnce(id: string, deps: Partial<SoundGateDeps> = {}): Promise<boolean> {
    const { play, now, locks, isVisible } = { ...defaultDeps(), ...deps }

    const decide = (): boolean => {
        if (!isNotificationSoundOn() || isClassroomOpen(now())) {
            return false
        }

        const record = readSoundRecord()
        const at = now()

        if (record.recentIds.includes(id) || at - record.lastPlayedAt < SOUND_MIN_GAP_MS) {
            return false
        }

        // Only a chime that really played counts, so a tab that can't play yet leaves it to another.
        if (!play()) {
            return false
        }

        writeSoundRecord({
            lastPlayedAt: at,
            recentIds: [...record.recentIds, id].slice(-SOUND_RECENT_IDS),
        })

        return true
    }

    if (!locks) {
        return isVisible() ? decide() : false
    }

    try {
        return await locks.request(SOUND_LOCK_NAME, decide)
    } catch {
        return false
    }
}
