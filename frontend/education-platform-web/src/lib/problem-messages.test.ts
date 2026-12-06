import { describe, expect, it } from 'vitest'

import { ApiError } from './api-client'
import { getContentProblemKey, getProblemMessageKey, getProblemNumber, shouldRefetchCourse, type ProblemAction } from './problem-messages'

function problem(status: number, detail?: string, title?: string) {
    return new ApiError(`API request failed with status ${status}`, status, { status, title, detail })
}

// 007 SC-002: each server text in the contract's "Known texts" table. If the backend changes one of
// these, this test fails and the table must be updated.
describe('getProblemMessageKey known texts', () => {
    it.each<[ProblemAction, string, string]>([
        ['deleteCourse', 'Course has content; archive it instead.', 'courses.errors.deleteHasContent'],
        ['deleteCourse', 'Only draft courses can be deleted.', 'courses.errors.deleteNotDraft'],
        ['archiveCourse', 'Complete the live session before archiving the course.', 'courses.errors.archiveSessionLive'],
        ['archiveCourse', 'The course is already archived.', 'courses.errors.alreadyArchived'],
        ['archiveCourse', "The course's sessions changed while it was being archived. Try again.", 'courses.errors.concurrentChange'],
        ['updateCourse', 'Archived courses cannot be modified.', 'courses.errors.archived'],
        ['createCourse', 'An administrator must specify a teacher.', 'courses.errors.teacherRequired'],
        ['createCourse', 'The assigned teacher does not exist, is inactive, or does not have the Teacher role.', 'courses.errors.invalidTeacher'],
        ['planSession', 'Sessions of an archived course cannot be changed.', 'sessions.errors.courseArchived'],
        ['rescheduleSession', 'The session or its course changed while this request was running, so nothing was saved. Reload and try again.', 'sessions.errors.concurrentChange'],
        ['startSession', 'A session can be started from 15 minutes before its start time until its end time.', 'sessions.errors.outsideStartWindow'],
        ['planSession', "The course's teacher already has a scheduled or live session during this time.", 'sessions.errors.overlap'],
        ['removeStudent', 'Enrollment already withdrawn.', 'roster.errors.alreadyWithdrawn'],
        ['removeStudent', 'Course is archived.', 'roster.errors.courseArchived'],
    ])('%s: "%s"', (action, detail, key) => {
        expect(getProblemMessageKey(action, problem(409, detail))).toBe(key)
    })

    it('reads the title when the detail is not known', () => {
        expect(getProblemMessageKey('liftBlock', problem(409, 'Something else.', 'Student is not blocked.')))
            .toBe('roster.errors.notBlocked')
    })

    it("doesn't use another group's texts", () => {
        expect(getProblemMessageKey('planSession', problem(409, 'Course is archived.')))
            .toBe('sessions.errors.conflict')
    })
})

describe('getProblemMessageKey status fallbacks', () => {
    it.each<[number, string]>([
        [400, 'errors.validation'],
        [403, 'errors.notOwner'],
        [404, 'errors.notFound'],
        [409, 'courses.errors.conflict'],
        [429, 'errors.tooManyRequests'],
        [500, 'common.unexpectedError'],
        [503, 'common.unexpectedError'],
    ])('status %i → %s', (status, key) => {
        expect(getProblemMessageKey('publishCourse', problem(status, 'Unknown server text.'))).toBe(key)
    })

    it('uses each group for the 409 fallback', () => {
        expect(getProblemMessageKey('cancelSession', problem(409))).toBe('sessions.errors.conflict')
        expect(getProblemMessageKey('removeStudent', problem(409))).toBe('roster.errors.conflict')
    })

    it('says forbidden, not "not owner", for the teacher list', () => {
        expect(getProblemMessageKey('listTeachers', problem(403))).toBe('errors.forbidden')
    })

    it('treats a network failure as unexpected', () => {
        expect(getProblemMessageKey('createCourse', new TypeError('Failed to fetch'))).toBe('common.unexpectedError')
    })

    it('handles a body that is not ProblemDetails', () => {
        expect(getProblemMessageKey('createCourse', new ApiError('x', 409, 'plain text'))).toBe('courses.errors.conflict')
    })
})

describe('shouldRefetchCourse', () => {
    it('refetches after 403 and 409 only', () => {
        expect(shouldRefetchCourse(problem(403))).toBe(true)
        expect(shouldRefetchCourse(problem(409))).toBe(true)
        expect(shouldRefetchCourse(problem(400))).toBe(false)
        expect(shouldRefetchCourse(new Error('x'))).toBe(false)
    })
})

// 008 contract "Error texts": each fixed detail maps to its invitations key.
describe('getProblemMessageKey invitations', () => {
    it.each<[ProblemAction, number, string, string]>([
        ['sendInvitations', 409, 'Course is not published.', 'invitations.errors.notPublished'],
        ['sendInvitations', 409, 'Course has already started.', 'invitations.errors.started'],
        ['sendInvitations', 409, 'Invitations changed while sending. Try again.', 'invitations.errors.concurrentChange'],
        ['sendInvitations', 429, 'Daily invitation limit reached for this course.', 'invitations.errors.dailyLimit'],
        ['revokeInvitation', 409, 'Invitation is not pending.', 'invitations.errors.notPending'],
        ['declineInvitation', 409, 'This invitation is no longer valid.', 'invitations.errors.notValid'],
        ['declineInvitation', 403, 'This invitation is for another email address.', 'invitations.errors.otherEmail'],
    ])('%s %i "%s"', (action, status, detail, key) => {
        expect(getProblemMessageKey(action, problem(status, detail))).toBe(key)
    })

    it('uses notOwner for an owner-endpoint 403, and the plain 403 for a decline', () => {
        expect(getProblemMessageKey('sendInvitations', problem(403))).toBe('invitations.errors.notOwner')
        expect(getProblemMessageKey('listInvitations', problem(403))).toBe('invitations.errors.notOwner')
        expect(getProblemMessageKey('declineInvitation', problem(403))).toBe('errors.forbidden')
        expect(getProblemMessageKey('revokeInvitation', problem(409))).toBe('invitations.errors.conflict')
    })

    it('reads remainingToday from a 429', () => {
        const error = new ApiError('429', 429, { detail: 'Daily invitation limit reached for this course.', remainingToday: 3 })

        expect(getProblemNumber(error, 'remainingToday')).toBe(3)
        expect(getProblemNumber(problem(429), 'remainingToday')).toBeNull()
        expect(getProblemNumber(new Error('x'), 'remainingToday')).toBeNull()
    })
})

describe('getContentProblemKey', () => {
    const problem = (status: number, error?: string) => new ApiError('failed', status, error ? { error } : undefined)

    it.each([
        [problem(409, 'CourseArchived'), 'materials', 'materials.errors.archived'],
        [problem(409, 'CourseArchived'), 'faq', 'faq.errors.archived'],
        [problem(404, 'NotFound'), 'materials', 'errors.notFound'],
        [problem(403, 'Forbidden'), 'faq', 'errors.notOwner'],
        [problem(409, 'NotAvailable'), 'materials', 'materials.errors.notAvailable'],
        [problem(409, 'FaqLimitReached'), 'faq', 'faq.errors.limit'],
        [problem(409, 'OrderMismatch'), 'faq', 'faq.errors.orderMismatch'],
        [problem(400), 'faq', 'errors.validation'],
        [problem(500), 'materials', 'common.unexpectedError'],
        [new TypeError('offline'), 'materials', 'common.unexpectedError'],
    ] as const)('maps %o for %s to %s', (error, group, key) => {
        expect(getContentProblemKey(error, group)).toBe(key)
    })
})
