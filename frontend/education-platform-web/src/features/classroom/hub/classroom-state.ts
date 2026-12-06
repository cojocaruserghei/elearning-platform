import type {
    ClassroomChatMessage,
    ClassroomConnectionState,
    ClassroomParticipant,
    RaisedHand,
    ScanStatus,
} from '../types'

/** Everything the classroom screen knows from the hub (research R8). */
export interface ClassroomState {
    messages: ClassroomChatMessage[]
    participants: ClassroomParticipant[]
    raisedHands: RaisedHand[]
    allowedIds: string[]
    isRecording: boolean
    closed: boolean
    removed: boolean
    connection: ClassroomConnectionState
}

export type ClassroomAction =
    | { type: 'history', messages: ClassroomChatMessage[] }
    | { type: 'message', message: ClassroomChatMessage }
    | { type: 'materialUpdated', materialId: string, scanStatus: ScanStatus }
    | { type: 'participants', participants: ClassroomParticipant[] }
    | { type: 'participantJoined', participant: ClassroomParticipant }
    | { type: 'participantLeft', participantId: string }
    | { type: 'raisedHands', hands: RaisedHand[] }
    | { type: 'mediaPermissions', allowedIds: string[] }
    | { type: 'removed' }
    | { type: 'recording', isRecording: boolean }
    | { type: 'closed' }
    | { type: 'connection', connection: ClassroomConnectionState }

export function initialClassroomState(isRecording = false): ClassroomState {
    return {
        messages: [],
        participants: [],
        raisedHands: [],
        allowedIds: [],
        isRecording,
        closed: false,
        removed: false,
        connection: 'connecting',
    }
}

function bySendOrder(a: ClassroomChatMessage, b: ClassroomChatMessage): number {
    const order = Date.parse(a.sentAt) - Date.parse(b.sentAt)

    return order !== 0 ? order : a.id.localeCompare(b.id)
}

/** Messages by id in send order; the history after a reconnect overlaps what is already shown. */
export function mergeChatMessages(current: ClassroomChatMessage[], incoming: ClassroomChatMessage[]): ClassroomChatMessage[] {
    if (incoming.length === 0) {
        return current
    }

    const byId = new Map(current.map(message => [message.id, message]))

    for (const message of incoming) {
        byId.set(message.id, message)
    }

    return [...byId.values()].sort(bySendOrder)
}

/** Folds hub events into the screen's state. Pure, so it can be tested without a connection. */
export function classroomReducer(state: ClassroomState, action: ClassroomAction): ClassroomState {
    switch (action.type) {
        case 'history':
            return { ...state, messages: mergeChatMessages(state.messages, action.messages) }

        case 'message':
            return { ...state, messages: mergeChatMessages(state.messages, [action.message]) }

        case 'materialUpdated':
            return {
                ...state,
                messages: state.messages.map(message =>
                    message.sharedMaterial?.id === action.materialId
                        ? { ...message, sharedMaterial: { ...message.sharedMaterial, scanStatus: action.scanStatus } }
                        : message),
            }

        case 'participants':
            return { ...state, participants: action.participants }

        case 'participantJoined':
            return {
                ...state,
                participants: [
                    ...state.participants.filter(participant => participant.userId !== action.participant.userId),
                    action.participant,
                ],
            }

        case 'participantLeft':
            return {
                ...state,
                participants: state.participants.filter(participant => participant.userId !== action.participantId),
                raisedHands: state.raisedHands.filter(hand => hand.userId !== action.participantId),
            }

        case 'raisedHands':
            return { ...state, raisedHands: action.hands }

        case 'mediaPermissions':
            return { ...state, allowedIds: action.allowedIds }

        case 'removed':
            return { ...state, removed: true }

        case 'recording':
            return { ...state, isRecording: action.isRecording }

        case 'closed':
            return { ...state, closed: true }

        case 'connection':
            return { ...state, connection: action.connection }
    }
}
