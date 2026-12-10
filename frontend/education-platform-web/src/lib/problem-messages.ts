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
    | 'reassignTeacher'
    | 'planSession'
    | 'updateSession'
    | 'rescheduleSession'
    | 'cancelSession'
    | 'startSession'
    | 'completeSession'
    | 'removeStudent'
    | 'liftBlock'
    | 'listTeachers'
    | 'updateUserRoles'
    | 'updateUserStatus'
    | 'unlockUser'
    | 'sendInvitations'
    | 'listInvitations'
    | 'revokeInvitation'
    | 'declineInvitation'

type ActionGroup = 'courses' | 'sessions' | 'roster' | 'users' | 'invitations'

const groups: Record<ProblemAction, ActionGroup> = {
    createCourse: 'courses',
    updateCourse: 'courses',
    publishCourse: 'courses',
    unpublishCourse: 'courses',
    archiveCourse: 'courses',
    restoreCourse: 'courses',
    deleteCourse: 'courses',
    reassignTeacher: 'courses',
    planSession: 'sessions',
    updateSession: 'sessions',
    rescheduleSession: 'sessions',
    cancelSession: 'sessions',
    startSession: 'sessions',
    completeSession: 'sessions',
    removeStudent: 'roster',
    liftBlock: 'roster',
    listTeachers: 'users',
    updateUserRoles: 'users',
    updateUserStatus: 'users',
    unlockUser: 'users',
    sendInvitations: 'invitations',
    listInvitations: 'invitations',
    revokeInvitation: 'invitations',
    declineInvitation: 'invitations',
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
        // 027 contracts/course-teacher-api.md section 1.
        'The course already has this teacher.': 'courses.errors.sameTeacher',
        'Complete the live session before changing the teacher.': 'courses.errors.teacherChangeSessionLive',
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
    // 005 IdentityProblems, shown on 014's profile actions.
    users: {
        "Admins can't change their own roles or deactivate their own account. Ask another admin.":
            'users.errors.cannotChangeSelf',
        'Last active administrator.': 'users.errors.lastAdmin',
        'User was changed by another request.': 'users.errors.concurrentChange',
    },
    // 008 contract, "Error texts" (research R16).
    invitations: {
        'Course is not published.': 'invitations.errors.notPublished',
        'Course has already started.': 'invitations.errors.started',
        'Invitations changed while sending. Try again.': 'invitations.errors.concurrentChange',
        'Daily invitation limit reached for this course.': 'invitations.errors.dailyLimit',
        'Invitation is not pending.': 'invitations.errors.notPending',
        'This invitation is no longer valid.': 'invitations.errors.notValid',
        'This invitation is for another email address.': 'invitations.errors.otherEmail',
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
            return forbiddenKey(action, group)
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

function forbiddenKey(action: ProblemAction, group: ActionGroup): string {
    if (group === 'users' || action === 'declineInvitation') {
        return 'errors.forbidden'
    }

    // 008: only the course's teacher manages its invitations, never an Admin.
    return group === 'invitations' ? 'invitations.errors.notOwner' : 'errors.notOwner'
}

/** A number from the ProblemDetails extensions, such as 008's `remainingToday` on a 429. */
export function getProblemNumber(error: unknown, name: string): number | null {
    if (!(error instanceof ApiError) || typeof error.responseBody !== 'object' || error.responseBody === null) {
        return null
    }

    const value = (error.responseBody as Record<string, unknown>)[name]

    return typeof value === 'number' ? value : null
}

/** Whether the failure means the cached course may be out of date and should be read again. */
export function shouldRefetchCourse(error: unknown): boolean {
    return error instanceof ApiError && (error.status === 403 || error.status === 409)
}

/**
 * 012: the materials and FAQ endpoints send a stable code in `extensions.error`
 * (contracts/materials-api.md, contracts/faq-api.md), so these map by code, not by text.
 */
export function getContentProblemKey(error: unknown, group: 'materials' | 'faq'): string {
    if (!(error instanceof ApiError)) {
        return 'common.unexpectedError'
    }

    const body = error.responseBody
    const code = typeof body === 'object' && body !== null && typeof (body as { error?: unknown }).error === 'string'
        ? (body as { error: string }).error
        : null

    switch (code) {
        case 'CourseArchived':
            return `${group}.errors.archived`
        case 'NotFound':
            return 'errors.notFound'
        case 'Forbidden':
            return 'errors.notOwner'
        case 'NotAvailable':
            return 'materials.errors.notAvailable'
        case 'FaqLimitReached':
            return 'faq.errors.limit'
        case 'OrderMismatch':
            return 'faq.errors.orderMismatch'
    }

    switch (error.status) {
        case 400:
            return 'errors.validation'
        case 404:
            return 'errors.notFound'
        default:
            return 'common.unexpectedError'
    }
}
