import { describe, expect, it } from 'vitest'

import type { ClassroomChatMessage } from '../types'
import { classroomReducer, initialClassroomState, type ClassroomState } from './classroom-state'

// 017 research R8, contracts/classroom-hub.md.

function message(id: string, second: number, extra: Partial<ClassroomChatMessage> = {}): ClassroomChatMessage {
    return {
        id,
        senderId: 'u1',
        senderDisplayName: 'Ana',
        content: `Message ${id}`,
        sentAt: new Date(Date.UTC(2026, 11, 6, 9, 0, second)).toISOString(),
        ...extra,
    }
}

const start = initialClassroomState()

describe('classroomReducer', () => {
    it('fills the chat from the history', () => {
        const state = classroomReducer(start, { type: 'history', messages: [message('a', 1), message('b', 2)] })

        expect(state.messages.map(item => item.id)).toEqual(['a', 'b'])
    })

    it('appends new messages in send order', () => {
        let state = classroomReducer(start, { type: 'message', message: message('b', 2) })
        state = classroomReducer(state, { type: 'message', message: message('a', 1) })

        expect(state.messages.map(item => item.id)).toEqual(['a', 'b'])
    })

    it('does not duplicate messages when the history comes again after a reconnect', () => {
        let state = classroomReducer(start, { type: 'history', messages: [message('a', 1), message('b', 2)] })
        state = classroomReducer(state, { type: 'message', message: message('c', 3) })
        state = classroomReducer(state, { type: 'history', messages: [message('b', 2), message('c', 3), message('d', 4)] })

        expect(state.messages.map(item => item.id)).toEqual(['a', 'b', 'c', 'd'])
    })

    it('updates the shared material cards that show the material', () => {
        const card = { id: 'm1', fileName: 'week3.pdf', contentType: 'application/pdf', sizeBytes: 10, scanStatus: 'Pending' as const }
        let state = classroomReducer(start, {
            type: 'history',
            messages: [message('a', 1, { sharedMaterial: card }), message('b', 2)],
        })
        state = classroomReducer(state, { type: 'materialUpdated', materialId: 'm1', scanStatus: 'Clean' })

        expect(state.messages[0].sharedMaterial?.scanStatus).toBe('Clean')
        expect(state.messages[1].sharedMaterial).toBeUndefined()
    })

    it('tracks participants joining and leaving, and drops the hand of one who left', () => {
        let state: ClassroomState = classroomReducer(start, { type: 'participants', participants: [{ userId: 't', displayName: 'Teacher' }] })
        state = classroomReducer(state, { type: 'participantJoined', participant: { userId: 's', displayName: 'Sam' } })
        state = classroomReducer(state, { type: 'participantJoined', participant: { userId: 's', displayName: 'Sam' } })
        state = classroomReducer(state, { type: 'raisedHands', hands: [{ userId: 's', displayName: 'Sam', raisedAt: '2026-12-06T09:00:00Z' }] })

        expect(state.participants.map(item => item.userId)).toEqual(['t', 's'])

        state = classroomReducer(state, { type: 'participantLeft', participantId: 's' })

        expect(state.participants.map(item => item.userId)).toEqual(['t'])
        expect(state.raisedHands).toEqual([])
    })

    it('keeps the publishing permissions, the recording state and the connection state', () => {
        let state = classroomReducer(start, { type: 'mediaPermissions', allowedIds: ['s'] })
        state = classroomReducer(state, { type: 'recording', isRecording: true })
        state = classroomReducer(state, { type: 'connection', connection: 'reconnecting' })

        expect(state.allowedIds).toEqual(['s'])
        expect(state.isRecording).toBe(true)
        expect(state.connection).toBe('reconnecting')
    })

    it('marks the classroom closed and the current user removed', () => {
        expect(classroomReducer(start, { type: 'closed' }).closed).toBe(true)
        expect(classroomReducer(start, { type: 'removed' }).removed).toBe(true)
        expect(start.removed).toBe(false)
    })
})
