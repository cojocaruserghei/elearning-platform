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
        ['RecordingAvailable', '/courses/c1?tab=sessions'],
        ['MaterialAdded', '/courses/c1?tab=materials'],
        ['FaqUpdated', '/courses/c1?tab=materials'],
        ['MaterialRejected', '/courses/c1?tab=materials'],
        ['InvitationReceived', '/invitations'],
    ])('%s goes to %s', (type, expected) => {
        expect(notificationTarget({ type, payload: withCourse })).toBe(expected)
    })

    it('has no target for an unknown type', () => {
        expect(notificationTarget({ type: 'SomethingNew', payload: withCourse })).toBeNull()
    })

    it('has no course target without a course ID', () => {
        expect(notificationTarget({ type: 'SessionScheduled', payload: {} })).toBeNull()
    })
})
