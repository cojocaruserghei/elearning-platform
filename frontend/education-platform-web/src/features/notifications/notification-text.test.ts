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
