import type { CourseStatus } from '../courses/types'
import type { CourseSession } from './types'

/** Mirrors CourseSession.StartWindowLead in the domain (003 FR-005a). The server still decides. */
export const START_WINDOW_LEAD_MINUTES = 15

export type SessionAction = 'edit' | 'reschedule' | 'cancel' | 'start' | 'complete'

/** Whether `now` is inside the start window: 15 minutes before the start until the end. */
export function isInStartWindow(session: Pick<CourseSession, 'startsAt' | 'endsAt'>, now: Date): boolean {
    const opens = new Date(session.startsAt).getTime() - START_WINDOW_LEAD_MINUTES * 60_000
    const closes = new Date(session.endsAt).getTime()

    return now.getTime() >= opens && now.getTime() <= closes
}

/** The actions offered for a session, per the data-model.md "Session actions" table (research R13). */
export function getSessionActions(
    session: Pick<CourseSession, 'status' | 'startsAt' | 'endsAt'>,
    courseStatus: CourseStatus,
    now: Date,
): SessionAction[] {
    if (courseStatus === 'Archived') {
        return []
    }

    switch (session.status) {
        case 'Scheduled':
            return isInStartWindow(session, now)
                ? ['edit', 'reschedule', 'cancel', 'start']
                : ['edit', 'reschedule', 'cancel']
        case 'Live':
            return ['complete']
        default:
            return []
    }
}
