import { describe, expect, it } from 'vitest'

import { notificationTarget } from './notification-target'

const withCourse = { courseId: 'c1' }

// 011 research R5.
describe('notificationTarget', () => {
    it.each([
        ['DailyDigest', '/'],
        ['SessionScheduled', '/courses/c1?tab=sessions'],
        ['SessionRescheduled', '/courses/c1?tab=sessions'],
        ['SessionCancelled', '/courses/c1?tab=sessions'],
        ['RecordingAvailable', '/courses/c1?tab=recordings'],
        ['MaterialAdded', '/courses/c1?tab=materials'],
        ['FaqUpdated', '/courses/c1?tab=faq'],
        ['MaterialRejected', '/courses/c1?tab=materials'],
        ['InvitationReceived', '/invitations'],
        ['StudentEnrolled', '/courses/c1?tab=students'],
        ['CourseAssigned', '/courses/c1'],
    ])('%s goes to %s', (type, expected) => {
        expect(notificationTarget({ type, payload: withCourse })).toBe(expected)
    })

    it('opens the player for a RecordingAvailable notification with its recording ID (013)', () => {
        expect(notificationTarget({ type: 'RecordingAvailable', payload: { courseId: 'c1', recordingId: 'r1' } }))
            .toBe('/recordings/r1')
    })

    it('opens the classroom for a SessionStarted notification (017)', () => {
        expect(notificationTarget({ type: 'SessionStarted', payload: { courseId: 'c1', classroomId: 'r1' } }))
            .toBe('/classrooms/r1')
    })

    it('has no target for CourseUnassigned: the former teacher no longer manages the course (027)', () => {
        expect(notificationTarget({ type: 'CourseUnassigned', payload: withCourse })).toBeNull()
    })

    it('has no target for an unknown type', () => {
        expect(notificationTarget({ type: 'SomethingNew', payload: withCourse })).toBeNull()
    })

    it('has no course target without a course ID', () => {
        expect(notificationTarget({ type: 'SessionScheduled', payload: {} })).toBeNull()
        expect(notificationTarget({ type: 'StudentEnrolled', payload: {} })).toBeNull()
    })
})
