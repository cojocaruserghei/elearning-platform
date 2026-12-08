import { notificationTypes, type NotificationMessage } from '../types'
import type { NotificationSource } from './NotificationsRealtimeProvider'

/**
 * 022 contracts/ui.md "Announcer". A message is announced once per tab, if it is unread and not a daily
 * digest. The toast shows only in a visible tab that is not a classroom or the watch page; the sound goes
 * through the cross-tab gate. After a reconnect, only items under 60 seconds old are announced (R12).
 */
export const ANNOUNCED_IDS_KEPT = 100
export const CATCH_UP_MAX_AGE_MS = 60_000

const QUIET_ROUTES = [/^\/classrooms\/[^/]+\/?$/, /^\/classrooms\/[^/]+\/chat\/?$/, /^\/live-classes\/[^/]+\/watch\/?$/]

export function isQuietRoute(pathname: string): boolean {
    return QUIET_ROUTES.some(route => route.test(pathname))
}

export function isKnownType(type: string): boolean {
    return (notificationTypes as readonly string[]).includes(type)
}

/**
 * The key a message is announced under. A combined notification keeps its id but gets a new payload, so
 * its update is announced again (R12), while a catch-up of the same version is not.
 */
export function announcementKey(message: NotificationMessage): string {
    return `${message.id}:${JSON.stringify(message.payload)}`
}

export interface AnnouncerDeps {
    showToast: (message: NotificationMessage) => void
    playSound: (key: string) => void
    isVisible: () => boolean
    pathname: () => string
    now: () => number
}

export type Announcer = (message: NotificationMessage, source: NotificationSource) => void

export function createAnnouncer(deps: AnnouncerDeps): Announcer {
    const announced: string[] = []

    return (message, source) => {
        if (message.readAt !== null || message.type === 'DailyDigest') {
            return
        }

        if (source === 'catch-up') {
            const createdAt = Date.parse(message.createdAt)
            if (!Number.isFinite(createdAt) || deps.now() - createdAt >= CATCH_UP_MAX_AGE_MS) {
                return
            }
        }

        const key = announcementKey(message)
        if (announced.includes(key)) {
            return
        }

        announced.push(key)
        if (announced.length > ANNOUNCED_IDS_KEPT) {
            announced.splice(0, announced.length - ANNOUNCED_IDS_KEPT)
        }

        if (deps.isVisible() && !isQuietRoute(deps.pathname())) {
            deps.showToast(message)
        }

        deps.playSound(key)
    }
}
