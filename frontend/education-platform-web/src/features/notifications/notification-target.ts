import type { AppNotification } from './types'

/**
 * Where a clicked notification goes (research R5). The target page checks access itself; the
 * notification only links. Unknown types, or a payload without the needed ID, have no target.
 */
export function notificationTarget(notification: Pick<AppNotification, 'type' | 'payload'>): string | null {
    const courseId = typeof notification.payload.courseId === 'string' ? notification.payload.courseId : null
    const course = (tab: string) => (courseId ? `/courses/${courseId}?tab=${tab}` : null)
    // 029: without the question's ID, the list.
    const question = (id: unknown) =>
        courseId && typeof id === 'string' ? `/courses/${courseId}?tab=questions&question=${id}` : course('questions')

    switch (notification.type) {
        case 'DailyDigest':
            // The schedule page (010) replaces the dashboard here when it ships.
            return '/'
        case 'SessionScheduled':
        case 'SessionRescheduled':
        case 'SessionCancelled':
            return course('sessions')
        case 'RecordingAvailable':
            // 013: the player; older notifications without the ID open the course's recordings.
            return typeof notification.payload.recordingId === 'string'
                ? `/recordings/${notification.payload.recordingId}`
                : course('recordings')
        case 'MaterialAdded':
        case 'MaterialRejected':
            return course('materials')
        case 'FaqUpdated':
            return course('faq')
        case 'StudentEnrolled':
            return course('students')
        case 'StudentQuestion':
            return question(notification.payload.latestQuestionId)
        case 'QuestionAnswered':
            return question(notification.payload.questionId)
        case 'CourseAssigned':
            // 027: the new teacher opens the course; the former teacher can no longer manage it, so no link.
            return courseId ? `/courses/${courseId}` : null
        case 'InvitationReceived':
            return '/invitations'
        case 'SessionStarted':
            // 017: the classroom; after the session ended it says so and links to the course.
            return typeof notification.payload.classroomId === 'string'
                ? `/classrooms/${notification.payload.classroomId}`
                : course('sessions')
        default:
            return null
    }
}
