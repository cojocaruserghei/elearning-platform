import { useEffect } from 'react'

/**
 * 022 data-model.md "Classroom presence": while a classroom or the watch page is joined, it stamps this
 * key every 5 seconds, so every tab of the browser stays quiet (FR-012). A stamp counts while it is
 * under 12 seconds old, so a closed tab stops counting on its own.
 */
export const CLASSROOM_PRESENCE_KEY = 'edu-classroom-open'
export const CLASSROOM_HEARTBEAT_MS = 5_000
export const CLASSROOM_PRESENCE_FRESH_MS = 12_000

export function isClassroomOpen(now = Date.now()): boolean {
    try {
        const stamp = Number(localStorage.getItem(CLASSROOM_PRESENCE_KEY))

        return stamp > 0 && now - stamp < CLASSROOM_PRESENCE_FRESH_MS
    } catch {
        return false
    }
}

function stamp(): void {
    try {
        localStorage.setItem(CLASSROOM_PRESENCE_KEY, String(Date.now()))
    } catch {
        // Storage may be full or blocked; the classroom works without it.
    }
}

function clear(): void {
    try {
        localStorage.removeItem(CLASSROOM_PRESENCE_KEY)
    } catch {
        // As above.
    }
}

/** Keeps the presence stamp fresh while `active`, and removes it on leaving. */
export function useClassroomPresence(active: boolean): void {
    useEffect(() => {
        if (!active) {
            return undefined
        }

        stamp()
        const timer = setInterval(stamp, CLASSROOM_HEARTBEAT_MS)

        return () => {
            clearInterval(timer)
            clear()
        }
    }, [active])
}
