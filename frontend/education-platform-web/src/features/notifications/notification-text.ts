import type { TFunction } from 'i18next'

import { formatSessionTime } from '../../lib/date-time'
import type {
    AppNotification,
    CourseContentPayload,
    CourseTeacherChangedPayload,
    DailyDigestPayload,
    InvitationReceivedPayload,
    MaterialAddedPayload,
    QuestionAnsweredPayload,
    RecordingAvailablePayload,
    SessionChangedPayload,
    SessionStartedPayload,
    StudentEnrolledPayload,
    StudentQuestionPayload,
} from './types'

/** What a notification says. Every part is plain text, never HTML (research R4). */
export interface NotificationText {
    title: string
    body?: string
    detail?: string
}

const text = (value: unknown): string => (typeof value === 'string' ? value : '')

/**
 * The localized text of a notification, built from its payload. A type this build doesn't know, or a
 * payload missing fields, gives a generic text and never throws.
 */
export function describeNotification(
    notification: Pick<AppNotification, 'type' | 'payload'>,
    t: TFunction,
    language: string,
): NotificationText {
    try {
        return describe(notification, t, language) ?? { title: t('notifications.types.unknown') }
    } catch {
        return { title: t('notifications.types.unknown') }
    }
}

function describe(
    notification: Pick<AppNotification, 'type' | 'payload'>,
    t: TFunction,
    language: string,
): NotificationText | null {
    const time = (iso: string | undefined) => (iso ? formatSessionTime(iso, language) : '')
    const reason = (value: string | undefined) =>
        value ? t('notifications.reason', { reason: value }) : undefined

    switch (notification.type) {
        case 'DailyDigest': {
            const payload = notification.payload as unknown as DailyDigestPayload
            const teaching = payload.teaching?.length ?? 0
            const attending = payload.attending?.length ?? 0
            return {
                title: t('notifications.types.DailyDigest.title'),
                body: t('notifications.types.DailyDigest.body', { count: teaching + attending }),
            }
        }
        case 'SessionScheduled': {
            const payload = notification.payload as unknown as SessionChangedPayload
            return {
                title: t('notifications.types.SessionScheduled.title', { course: text(payload.courseTitle) }),
                body: t('notifications.types.SessionScheduled.body', {
                    session: text(payload.sessionTitle),
                    time: time(payload.startsAt),
                }),
                detail: payload.description || undefined,
            }
        }
        case 'SessionRescheduled': {
            const payload = notification.payload as unknown as SessionChangedPayload
            return {
                title: t('notifications.types.SessionRescheduled.title', { course: text(payload.courseTitle) }),
                body: t('notifications.types.SessionRescheduled.body', {
                    session: text(payload.sessionTitle),
                    time: time(payload.startsAt),
                }),
                detail: reason(payload.reason),
            }
        }
        case 'SessionCancelled': {
            const payload = notification.payload as unknown as SessionChangedPayload
            return {
                title: t('notifications.types.SessionCancelled.title', { course: text(payload.courseTitle) }),
                body: t('notifications.types.SessionCancelled.body', {
                    session: text(payload.sessionTitle),
                    time: time(payload.startsAt),
                }),
                detail: reason(payload.reason),
            }
        }
        case 'MaterialAdded': {
            const payload = notification.payload as unknown as MaterialAddedPayload
            return {
                title: t('notifications.types.MaterialAdded.title', {
                    count: typeof payload.count === 'number' ? payload.count : 1,
                    course: text(payload.courseTitle),
                }),
                body: text(payload.latestTitle) || undefined,
            }
        }
        case 'FaqUpdated':
        case 'MaterialRejected': {
            const payload = notification.payload as unknown as CourseContentPayload
            return {
                title: t(`notifications.types.${notification.type}.title`, { course: text(payload.courseTitle) }),
                body: text(payload.itemTitle) || undefined,
            }
        }
        case 'RecordingAvailable': {
            const payload = notification.payload as unknown as RecordingAvailablePayload
            return {
                title: t('notifications.types.RecordingAvailable.title', { course: text(payload.courseTitle) }),
                body: text(payload.sessionTitle) || undefined,
            }
        }
        case 'InvitationReceived': {
            const payload = notification.payload as unknown as InvitationReceivedPayload
            return {
                title: t('notifications.types.InvitationReceived.title', { course: text(payload.courseTitle) }),
                body: t('notifications.types.InvitationReceived.body', { name: text(payload.invitedByName) }),
            }
        }
        case 'SessionStarted': {
            const payload = notification.payload as unknown as SessionStartedPayload
            return {
                title: t('notifications.types.SessionStarted.title', {
                    session: text(payload.sessionTitle),
                    course: text(payload.courseTitle),
                }),
            }
        }
        case 'StudentEnrolled': {
            // 025: the combined wording leaves invitations out (FR-002).
            const payload = notification.payload as unknown as StudentEnrolledPayload
            const count = typeof payload.count === 'number' && payload.count > 1 ? payload.count : 1
            const values = {
                student: text(payload.latestStudentName) || t('notifications.types.StudentEnrolled.someone'),
                course: text(payload.courseTitle),
            }

            if (count > 1) {
                return { title: t('notifications.types.StudentEnrolled.combined', { ...values, count: count - 1 }) }
            }

            return {
                title: payload.latestViaInvitation === true
                    ? t('notifications.types.StudentEnrolled.invitation', values)
                    : t('notifications.types.StudentEnrolled.title', values),
            }
        }
        case 'StudentQuestion': {
            const payload = notification.payload as unknown as StudentQuestionPayload
            const course = text(payload.courseTitle)
            if (typeof payload.count === 'number' && payload.count > 1) {
                return { title: t('notifications.types.StudentQuestion.combined', { course, count: payload.count }) }
            }

            const values = { course, student: text(payload.latestStudentName) || t('questions.aStudent') }
            return {
                title: payload.latestIsFollowUp === true
                    ? t('notifications.types.StudentQuestion.followUp', values)
                    : t('notifications.types.StudentQuestion.title', values),
            }
        }
        case 'QuestionAnswered': {
            const payload = notification.payload as unknown as QuestionAnsweredPayload
            const course = text(payload.courseTitle)
            return {
                title: typeof payload.count === 'number' && payload.count > 1
                    ? t('notifications.types.QuestionAnswered.combined', { course, count: payload.count })
                    : t('notifications.types.QuestionAnswered.title', { course }),
            }
        }
        case 'CourseAssigned':
        case 'CourseUnassigned': {
            const payload = notification.payload as unknown as CourseTeacherChangedPayload
            return {
                title: t(`notifications.types.${notification.type}.title`, { course: text(payload.courseTitle) }),
            }
        }
        default:
            return null
    }
}

/** The badge text: the exact count up to 99, then "99+". */
export function formatUnreadCount(count: number): string {
    return count > 99 ? '99+' : String(count)
}

/** "5 minutes ago", in the given language. */
export function formatRelativeTime(iso: string, language: string, now: Date = new Date()): string {
    const seconds = Math.round((new Date(iso).getTime() - now.getTime()) / 1000)
    const format = new Intl.RelativeTimeFormat(language, { numeric: 'auto' })
    const absolute = Math.abs(seconds)

    if (absolute < 60) {
        return format.format(seconds, 'second')
    }

    if (absolute < 3600) {
        return format.format(Math.round(seconds / 60), 'minute')
    }

    if (absolute < 86_400) {
        return format.format(Math.round(seconds / 3600), 'hour')
    }

    return format.format(Math.round(seconds / 86_400), 'day')
}
