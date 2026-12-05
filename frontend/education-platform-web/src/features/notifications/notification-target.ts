import type { AppNotification } from './types'

/**
 * Where a clicked notification goes (research R5). The target page checks access itself; the
 * notification only links. Unknown types, or a payload without the needed ID, have no target.
 */
export function notificationTarget(notification: Pick<AppNotification, 'type' | 'payload'>): string | null {
    const courseId = typeof notification.payload.courseId === 'string' ? notification.payload.courseId : null
    const course = (tab: string) => (courseId ? `/courses/${courseId}?tab=${tab}` : null)

    switch (notification.type) {
        case 'DailyDigest':
            // The schedule page (010) replaces the dashboard here when it ships.
            return '/'
        case 'SessionScheduled':
        case 'SessionRescheduled':
        case 'SessionCancelled':
        case 'RecordingAvailable':
            return course('sessions')
        case 'MaterialAdded':
        case 'FaqUpdated':
        case 'MaterialRejected':
            return course('materials')
        case 'InvitationReceived':
            return '/invitations'
        default:
            return null
    }
}
