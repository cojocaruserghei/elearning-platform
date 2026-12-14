/** 011 contracts/notifications-api.md. Backend owns these shapes. */

export const notificationTypes = [
    'DailyDigest',
    'SessionScheduled',
    'SessionRescheduled',
    'SessionCancelled',
    'MaterialAdded',
    'FaqUpdated',
    'MaterialRejected',
    'RecordingAvailable',
    'InvitationReceived',
    'SessionStarted',
    'StudentEnrolled',
    'CourseAssigned',
    'CourseUnassigned',
    'StudentQuestion',
    'QuestionAnswered',
] as const

export type NotificationType = (typeof notificationTypes)[number]

export interface SessionChangedPayload {
    courseId: string
    courseTitle: string
    sessionId: string
    sessionTitle: string
    startsAt: string
    endsAt: string
    previousStartsAt?: string
    previousEndsAt?: string
    description?: string
    reason?: string
}

export interface DigestSessionItem {
    courseId: string
    courseTitle: string
    sessionId: string
    sessionTitle: string
    startsAt: string
    endsAt: string
}

export interface DailyDigestPayload {
    date: string
    teaching: DigestSessionItem[]
    attending: DigestSessionItem[]
}

export interface MaterialAddedPayload {
    courseId: string
    courseTitle: string
    count: number
    latestTitle: string
}

export interface CourseContentPayload {
    courseId: string
    courseTitle: string
    itemTitle: string
}

export interface RecordingAvailablePayload {
    courseId: string
    courseTitle: string
    sessionId: string
    sessionTitle: string
    /** 013: missing on notifications created before recordings shipped. */
    recordingId?: string
}

/** 017 contracts/session-started-notification.md. */
export interface SessionStartedPayload {
    courseId: string
    courseTitle: string
    sessionId: string
    sessionTitle: string
    classroomId: string
}

/** 025 contracts/student-enrolled-notification.md. An empty `latestStudentName` means the student has no name. */
export interface StudentEnrolledPayload {
    courseId: string
    courseTitle: string
    count: number
    latestStudentName: string
    latestViaInvitation: boolean
}

/** 027 contracts/notifications.md: CourseAssigned and CourseUnassigned. */
export interface CourseTeacherChangedPayload {
    courseId: string
    courseTitle: string
}

/** 029 contracts/notifications.md. An empty `latestStudentName` means the student has no name. */
export interface StudentQuestionPayload {
    courseId: string
    courseTitle: string
    count: number
    latestStudentName: string
    latestIsFollowUp: boolean
    latestQuestionId: string
}

/** 029 contracts/notifications.md. */
export interface QuestionAnsweredPayload {
    courseId: string
    courseTitle: string
    questionId: string
    count: number
}

export interface InvitationReceivedPayload {
    invitationId: string
    courseId: string
    courseTitle: string
    invitedByName: string
}

/**
 * One notification. `type` stays a string: the API may add a type this build doesn't know yet, which
 * must show a generic text instead of failing.
 */
export interface AppNotification {
    id: string
    type: string
    payload: Record<string, unknown>
    createdAt: string
    readAt: string | null
}

export interface GetNotificationsResponse {
    items: AppNotification[]
    totalCount: number
    pageNumber: number
    pageSize: number
    totalPages: number
}

export interface UnreadCountResponse {
    count: number
}

/** `updatedAt` is null when the user never changed the choice. */
export interface NotificationPreferences {
    emailNotificationsEnabled: boolean
    updatedAt: string | null
}

export interface UpdateNotificationPreferencesRequest {
    emailNotificationsEnabled: boolean
}

/**
 * 022 contracts/notifications-hub.md: the body of `NotificationReceived` and `NotificationUpdated`, the
 * same shape as one item of the list.
 */
export type NotificationMessage = AppNotification
