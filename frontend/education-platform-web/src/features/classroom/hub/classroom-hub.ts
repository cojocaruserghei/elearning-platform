import {
    HttpTransportType,
    HubConnectionBuilder,
    HubConnectionState,
    LogLevel,
    type HubConnection,
} from '@microsoft/signalr'

import { apiBaseUrl } from '../../../lib/api-client'
import { tokenStorage } from '../../auth/token-storage'
import type { ClassroomChatMessage, ClassroomParticipant, RaisedHand, ScanStatus } from '../types'

/** Automatic reconnect delays (research R1): about 27 s in all, then "Connection lost" with Retry. */
export const RECONNECT_DELAYS_MS = [0, 2_000, 5_000, 10_000, 10_000]

/** Every server → client event of `ClassroomHub` (contracts/classroom-hub.md). */
export interface ClassroomHubEvents {
    ChatHistoryReceived: (messages: ClassroomChatMessage[]) => void
    MessageReceived: (message: ClassroomChatMessage) => void
    SharedMaterialUpdated: (update: { materialId: string, scanStatus: ScanStatus }) => void
    ParticipantsUpdated: (participants: ClassroomParticipant[]) => void
    ParticipantJoined: (participant: ClassroomParticipant) => void
    ParticipantLeft: (participantId: string) => void
    RaisedHandsUpdated: (hands: RaisedHand[]) => void
    MediaPermissionsUpdated: (allowedIds: string[]) => void
    ParticipantAllowed: (participantId: string) => void
    ParticipantRemoved: (classroomId: string) => void
    RecordingStateChanged: (state: { isRecording: boolean }) => void
    ClassroomClosed: (classroomId: string) => void
}

export type ClassroomHubEventName = keyof ClassroomHubEvents

export const CLASSROOM_HUB_EVENTS: ClassroomHubEventName[] = [
    'ChatHistoryReceived',
    'MessageReceived',
    'SharedMaterialUpdated',
    'ParticipantsUpdated',
    'ParticipantJoined',
    'ParticipantLeft',
    'RaisedHandsUpdated',
    'MediaPermissionsUpdated',
    'ParticipantAllowed',
    'ParticipantRemoved',
    'RecordingStateChanged',
    'ClassroomClosed',
]

/**
 * The connection to `/hubs/classrooms/{classroomId}` (research R1). The bearer token travels as
 * `access_token`, which the API reads for this path only; it is never logged (log level Warning).
 */
export function createClassroomHub(classroomId: string): ClassroomHub {
    const connection = new HubConnectionBuilder()
        .withUrl(`${apiBaseUrl}/hubs/classrooms/${classroomId}`, {
            accessTokenFactory: () => tokenStorage.getAccessToken() ?? '',
            transport: HttpTransportType.WebSockets | HttpTransportType.LongPolling,
        })
        .withAutomaticReconnect(RECONNECT_DELAYS_MS)
        .configureLogging(LogLevel.Warning)
        .build()

    return new ClassroomHub(connection)
}

/** Typed events and methods over a SignalR connection. */
export class ClassroomHub {
    readonly connection: HubConnection

    constructor(connection: HubConnection) {
        this.connection = connection
    }

    get state(): HubConnectionState {
        return this.connection.state
    }

    on<TName extends ClassroomHubEventName>(name: TName, handler: ClassroomHubEvents[TName]): () => void {
        const callback = handler as (...args: unknown[]) => void
        this.connection.on(name, callback)

        return () => this.connection.off(name, callback)
    }

    start(): Promise<void> {
        return this.connection.start()
    }

    stop(): Promise<void> {
        return this.connection.stop()
    }

    sendMessage(content: string): Promise<void> {
        return this.connection.invoke('SendMessage', content)
    }

    shareMaterial(materialId: string, content: string | null): Promise<void> {
        return this.connection.invoke('ShareMaterial', materialId, content)
    }

    raiseHand(): Promise<void> {
        return this.connection.invoke('RaiseHand')
    }

    lowerHand(): Promise<void> {
        return this.connection.invoke('LowerHand')
    }

    lowerParticipantHand(participantId: string): Promise<void> {
        return this.connection.invoke('LowerParticipantHand', participantId)
    }

    /** Lets a student publish camera, microphone and screen share (004 FR-011b). */
    allowMedia(participantId: string): Promise<void> {
        return this.connection.invoke('AllowMedia', participantId)
    }

    /** Takes the student's publishing back. */
    revokeMedia(participantId: string): Promise<void> {
        return this.connection.invoke('RevokeMedia', participantId)
    }

    /** Lets a removed participant back in (004 FR-011a). */
    allowParticipant(participantId: string): Promise<void> {
        return this.connection.invoke('AllowParticipant', participantId)
    }

    removeParticipant(participantId: string): Promise<void> {
        return this.connection.invoke('RemoveParticipant', participantId)
    }
}

/** The message of a `HubException`, without SignalR's "An unexpected error…" prefix. */
export function hubErrorMessage(error: unknown): string | null {
    if (!(error instanceof Error)) {
        return null
    }

    const match = /HubException: (.*)$/.exec(error.message)

    return match ? match[1] : null
}
