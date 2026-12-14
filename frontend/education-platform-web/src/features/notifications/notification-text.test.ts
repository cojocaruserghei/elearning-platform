import { describe, expect, it } from 'vitest'

import i18n from '../../i18n'
import { describeNotification, formatRelativeTime, formatUnreadCount } from './notification-text'
import { notificationTypes } from './types'

const session = {
    courseId: 'c1',
    courseTitle: 'Algebra I',
    sessionId: 's1',
    sessionTitle: 'Linear equations',
    startsAt: '2026-12-06T15:00:00Z',
    endsAt: '2026-12-06T16:00:00Z',
}

const payloads: Record<string, Record<string, unknown>> = {
    DailyDigest: { date: '2026-12-05', teaching: [session], attending: [session, session] },
    SessionScheduled: { ...session, description: 'Bring a calculator' },
    SessionRescheduled: { ...session, previousStartsAt: '2026-12-05T15:00:00Z', reason: 'Teacher is ill' },
    SessionCancelled: { ...session, reason: 'Holiday' },
    MaterialAdded: { courseId: 'c1', courseTitle: 'Algebra I', count: 3, latestTitle: 'Slides' },
    FaqUpdated: { courseId: 'c1', courseTitle: 'Algebra I', itemTitle: 'Exam dates' },
    MaterialRejected: { courseId: 'c1', courseTitle: 'Algebra I', itemTitle: 'Notes' },
    RecordingAvailable: { courseId: 'c1', courseTitle: 'Algebra I', sessionId: 's1', sessionTitle: 'Linear equations' },
    InvitationReceived: { invitationId: 'i1', courseId: 'c1', courseTitle: 'Algebra I', invitedByName: 'Maria' },
    SessionStarted: { courseId: 'c1', courseTitle: 'Algebra I', sessionId: 's1', sessionTitle: 'Week 3', classroomId: 'r1' },
    StudentEnrolled: { courseId: 'c1', courseTitle: 'Algebra I', count: 1, latestStudentName: 'Ana', latestViaInvitation: false },
    CourseAssigned: { courseId: 'c1', courseTitle: 'Algebra I' },
    CourseUnassigned: { courseId: 'c1', courseTitle: 'Algebra I' },
    StudentQuestion: {
        courseId: 'c1', courseTitle: 'Algebra I', count: 1, latestStudentName: 'Ana', latestIsFollowUp: false, latestQuestionId: 'q1',
    },
    QuestionAnswered: { courseId: 'c1', courseTitle: 'Algebra I', questionId: 'q1', count: 1 },
}

const describeIn = (language: string, type: string, payload: Record<string, unknown>) =>
    describeNotification({ type, payload }, i18n.getFixedT(language), language)

// 011 research R4, R15, UX CHK001.
describe('describeNotification', () => {
    it.each(['en', 'ro', 'ru'])('gives every known type a text of its own in %s', language => {
        const unknown = describeIn(language, 'Unknown', {}).title

        for (const type of notificationTypes) {
            const text = describeIn(language, type, payloads[type])
            expect(text.title, type).not.toBe(unknown)
            expect(text.title, type).not.toContain('notifications.')
            expect(text.title, type).not.toContain('{{')
        }
    })

    it('names the course, the session and the time', () => {
        const text = describeIn('en', 'SessionScheduled', payloads.SessionScheduled)

        expect(text.title).toBe('New session in Algebra I')
        expect(text.body).toContain('Linear equations')
        expect(text.body).toContain('2026')
        expect(text.detail).toBe('Bring a calculator')
    })

    it('says which session of which course is live (017)', () => {
        expect(describeIn('en', 'SessionStarted', payloads.SessionStarted).title).toBe('Week 3 in Algebra I is live')
    })

    it('tells a teacher a course was assigned to them or moved away (027)', () => {
        expect(describeIn('en', 'CourseAssigned', payloads.CourseAssigned).title).toBe('You now teach Algebra I')
        expect(describeIn('en', 'CourseUnassigned', payloads.CourseUnassigned).title)
            .toBe('Algebra I was moved to another teacher')
    })

    it('shows the reason of a reschedule or cancel', () => {
        expect(describeIn('en', 'SessionRescheduled', payloads.SessionRescheduled).detail).toBe('Reason: Teacher is ill')
        expect(describeIn('en', 'SessionCancelled', payloads.SessionCancelled).detail).toBe('Reason: Holiday')
    })

    it('counts the digest sessions with plural forms', () => {
        expect(describeIn('en', 'DailyDigest', payloads.DailyDigest).body).toBe('3 sessions today')
        expect(describeIn('ru', 'DailyDigest', payloads.DailyDigest).body).toBe('3 занятия сегодня')
        expect(describeIn('en', 'DailyDigest', { date: '2026-12-05', teaching: [session], attending: [] }).body)
            .toBe('1 session today')
    })

    it('uses plural forms for combined materials', () => {
        expect(describeIn('en', 'MaterialAdded', payloads.MaterialAdded).title).toBe('3 new materials in Algebra I')
        expect(describeIn('ro', 'MaterialAdded', { ...payloads.MaterialAdded, count: 1 }).title)
            .toBe('Material nou la Algebra I')
    })

    // 025 contracts/student-enrolled-notification.md.
    it.each([
        ['en', false, 'Ana enrolled in Algebra I'],
        ['en', true, 'Ana accepted your invitation to Algebra I'],
        ['ro', false, 'Ana s-a înscris la Algebra I'],
        ['ro', true, 'Ana a acceptat invitația la Algebra I'],
        ['ru', false, 'Новый студент на курсе Algebra I: Ana'],
        ['ru', true, 'Приглашение на курс Algebra I принято: Ana'],
    ])('describes one enrollment in %s (invitation: %s)', (language, latestViaInvitation, expected) => {
        expect(describeIn(language as string, 'StudentEnrolled', { ...payloads.StudentEnrolled, latestViaInvitation }))
            .toEqual({ title: expected })
    })

    it.each([
        ['en', 2, 'Ana and 1 other student enrolled in Algebra I'],
        ['en', 5, 'Ana and 4 other students enrolled in Algebra I'],
        ['ro', 2, 'Ana și încă 1 student s-au înscris la Algebra I'],
        ['ro', 5, 'Ana și încă 4 studenți s-au înscris la Algebra I'],
        ['ro', 22, 'Ana și încă 21 de studenți s-au înscris la Algebra I'],
        ['ru', 2, 'Ana и ещё 1 студент записались на курс Algebra I'],
        ['ru', 3, 'Ana и ещё 2 студента записались на курс Algebra I'],
        ['ru', 6, 'Ana и ещё 5 студентов записались на курс Algebra I'],
    ])('combines enrollments in %s with a count of %s, without the invitation', (language, count, expected) => {
        const payload = { ...payloads.StudentEnrolled, count, latestViaInvitation: true }

        expect(describeIn(language as string, 'StudentEnrolled', payload).title).toBe(expected)
    })

    it('says "A student" when the student has no name', () => {
        expect(describeIn('en', 'StudentEnrolled', { ...payloads.StudentEnrolled, latestStudentName: '' }).title)
            .toBe('A student enrolled in Algebra I')
        expect(describeIn('ru', 'StudentEnrolled', { ...payloads.StudentEnrolled, latestStudentName: '' }).title)
            .toBe('Новый студент на курсе Algebra I: Студент')
    })

    // 029 contracts/notifications.md "Text".
    it.each([
        ['en', { latestIsFollowUp: false }, 'Ana asked a question in Algebra I'],
        ['en', { latestIsFollowUp: true }, 'Ana wrote back in Algebra I'],
        ['en', { latestStudentName: '' }, 'A student asked a question in Algebra I'],
        ['en', { count: 3 }, '3 new messages from students in Algebra I'],
        ['ro', { latestIsFollowUp: false }, 'Ana a pus o întrebare la Algebra I'],
        ['ro', { latestIsFollowUp: true }, 'Ana a scris din nou la Algebra I'],
        ['ro', { count: 3 }, '3 mesaje noi de la studenți la Algebra I'],
        ['ro', { count: 20 }, '20 de mesaje noi de la studenți la Algebra I'],
        ['ru', { latestIsFollowUp: false }, 'Новый вопрос на курсе Algebra I: Ana'],
        ['ru', { latestIsFollowUp: true }, 'Новое сообщение на курсе Algebra I: Ana'],
        ['ru', { count: 3 }, '3 новых сообщения от студентов на курсе Algebra I'],
        ['ru', { count: 5 }, '5 новых сообщений от студентов на курсе Algebra I'],
        ['ru', { count: 21 }, '21 новое сообщение от студентов на курсе Algebra I'],
    ])('tells the teacher about questions in %s (%j)', (language, changes, expected) => {
        expect(describeIn(language as string, 'StudentQuestion', { ...payloads.StudentQuestion, ...changes as object }))
            .toEqual({ title: expected })
    })

    it.each([
        ['en', 1, 'Your question in Algebra I was answered'],
        ['en', 3, '3 new replies to your question in Algebra I'],
        ['ro', 1, 'Ai primit un răspuns la întrebarea ta de la Algebra I'],
        ['ro', 3, '3 răspunsuri noi la întrebarea ta de la Algebra I'],
        ['ro', 20, '20 de răspunsuri noi la întrebarea ta de la Algebra I'],
        ['ru', 1, 'На ваш вопрос на курсе Algebra I ответили'],
        ['ru', 2, '2 новых ответа на ваш вопрос на курсе Algebra I'],
        ['ru', 5, '5 новых ответов на ваш вопрос на курсе Algebra I'],
    ])('tells the student about answers in %s with a count of %s', (language, count, expected) => {
        expect(describeIn(language as string, 'QuestionAnswered', { ...payloads.QuestionAnswered, count }).title)
            .toBe(expected)
    })

    it('gives a type it does not know the generic text', () => {
        expect(describeIn('en', 'SomethingNew', { anything: 1 })).toEqual({ title: 'You have a new notification' })
    })

    it('never throws on a payload with missing fields', () => {
        for (const type of notificationTypes) {
            expect(() => describeIn('en', type, {})).not.toThrow()
        }
    })

    it('keeps markup as plain text', () => {
        const text = describeIn('en', 'SessionScheduled', { ...session, courseTitle: '<b>Algebra</b>' })

        expect(text.title).toBe('New session in <b>Algebra</b>')
    })
})

describe('formatUnreadCount', () => {
    it.each([[0, '0'], [7, '7'], [99, '99'], [100, '99+'], [2500, '99+']])('%i gives %s', (count, expected) => {
        expect(formatUnreadCount(count)).toBe(expected)
    })
})

describe('formatRelativeTime', () => {
    const now = new Date('2026-12-05T10:00:00Z')

    it.each([
        ['2026-12-05T09:55:00Z', '5 minutes ago'],
        ['2026-12-05T07:00:00Z', '3 hours ago'],
        ['2026-12-03T10:00:00Z', '2 days ago'],
    ])('%s is %s', (iso, expected) => {
        expect(formatRelativeTime(iso, 'en', now)).toBe(expected)
    })
})
