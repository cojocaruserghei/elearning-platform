import { ApiError } from './api-client'

/**
 * Maps a failed API call to a translation key (007 research R3, SC-002). The backend's ProblemDetails
 * carry English text with no stable code, so known texts map to their own key and everything else falls
 * back by status. A raw status code or server text is never shown.
 */
export type ProblemAction =
    | 'createCourse'
    | 'updateCourse'
    | 'publishCourse'
    | 'unpublishCourse'
    | 'archiveCourse'
    | 'restoreCourse'
    | 'deleteCourse'
    | 'planSession'
    | 'updateSession'
    | 'rescheduleSession'
    | 'cancelSession'
    | 'startSession'
    | 'completeSession'
    | 'removeStudent'
    | 'liftBlock'
    | 'listTeachers'

type ActionGroup = 'courses' | 'sessions' | 'roster' | 'users'

const groups: Record<ProblemAction, ActionGroup> = {
    createCourse: 'courses',
    updateCourse: 'courses',
    publishCourse: 'courses',
    unpublishCourse: 'courses',
    archiveCourse: 'courses',
    restoreCourse: 'courses',
    deleteCourse: 'courses',
    planSession: 'sessions',
    updateSession: 'sessions',
    rescheduleSession: 'sessions',
    cancelSession: 'sessions',
    startSession: 'sessions',
    completeSession: 'sessions',
    removeStudent: 'roster',
    liftBlock: 'roster',
    listTeachers: 'users',
}

/** Server texts as the backend sends them today (contract, "Known texts"). */
const knownTexts: Partial<Record<ActionGroup, Record<string, string>>> = {
    courses: {
        'Course has content; archive it instead.': 'courses.errors.deleteHasContent',
        'Only draft courses can be deleted.': 'courses.errors.deleteNotDraft',
        'Complete the live session before archiving the course.': 'courses.errors.archiveSessionLive',
        'The course is already archived.': 'courses.errors.alreadyArchived',
        "The course's sessions changed while it was being archived. Try again.": 'courses.errors.concurrentChange',
        'Archived courses cannot be modified.': 'courses.errors.archived',
        'An administrator must specify a teacher.': 'courses.errors.teacherRequired',
        'The assigned teacher does not exist, is inactive, or does not have the Teacher role.':
            'courses.errors.invalidTeacher',
    },
    sessions: {
        'Sessions of an archived course cannot be changed.': 'sessions.errors.courseArchived',
        'The session or its course changed while this request was running, so nothing was saved. Reload and try again.':
            'sessions.errors.concurrentChange',
        'A session can be started from 15 minutes before its start time until its end time.':
            'sessions.errors.outsideStartWindow',
        "The course's teacher already has a scheduled or live session during this time.": 'sessions.errors.overlap',
    },
    roster: {
        'Enrollment already withdrawn.': 'roster.errors.alreadyWithdrawn',
        'Course is archived.': 'roster.errors.courseArchived',
        'Student is not blocked.': 'roster.errors.notBlocked',
    },
}

interface ProblemBody {
    title?: unknown
    detail?: unknown
}

function readText(body: unknown, field: keyof ProblemBody): string | null {
    if (typeof body !== 'object' || body === null) {
        return null
    }

    const value = (body as ProblemBody)[field]

    return typeof value === 'string' ? value.trim() : null
}

export function getProblemMessageKey(action: ProblemAction, error: unknown): string {
    if (!(error instanceof ApiError)) {
        return 'common.unexpectedError'
    }

    const group = groups[action]
    const texts = knownTexts[group] ?? {}

    for (const field of ['detail', 'title'] as const) {
        const text = readText(error.responseBody, field)

        if (text && texts[text]) {
            return texts[text]
        }
    }

    switch (error.status) {
        case 400:
            return 'errors.validation'
        case 403:
            return group === 'users' ? 'errors.forbidden' : 'errors.notOwner'
        case 404:
            return 'errors.notFound'
        case 409:
            return `${group}.errors.conflict`
        case 429:
            return 'errors.tooManyRequests'
        default:
            return 'common.unexpectedError'
    }
}

/** Whether the failure means the cached course may be out of date and should be read again. */
export function shouldRefetchCourse(error: unknown): boolean {
    return error instanceof ApiError && (error.status === 403 || error.status === 409)
}
