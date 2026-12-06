// 017 contracts/classroom-hub.md and contracts/sessions-and-chat-api.md.

// The material's scan status (012 `ScanStatus`; data-model.md calls Infected "Rejected").
export type ScanStatus = 'Pending' | 'Clean' | 'Infected'

/** POST /api/classrooms/{id}/join. The access token is never logged or stored beyond the connection. */
export interface JoinClassroomResponse {
    serverUrl: string
    accessToken: string
    expiresAt: string
    participantId: string
    displayName: string
    isModerator: boolean
    canPublishMedia: boolean
}

/** GET /api/classrooms/{id}. */
export interface ClassroomDetails {
    id: string
    courseSessionId: string
    courseId: string
    courseTitle: string
    sessionTitle: string
    startsAt: string
    endsAt: string
    classroomStatus: 'Open' | 'Closed'
    sessionStatus: string
    createdAt: string
    closedAt: string | null
    isRecording: boolean
    isModerator: boolean
    isCourseTeacher: boolean
}

export interface SharedMaterialCard {
    id: string
    fileName: string
    contentType: string
    sizeBytes: number
    scanStatus: ScanStatus
}

export interface ClassroomChatMessage {
    id: string
    senderId: string
    senderDisplayName: string
    content: string
    sentAt: string
    /** Null for a text message, and for a shared material that was deleted since. */
    sharedMaterial?: SharedMaterialCard | null
}

export interface ClassroomChatPage {
    items: ClassroomChatMessage[]
    totalCount: number
    pageNumber: number
    pageSize: number
    totalPages: number
}

export interface ClassroomParticipant {
    userId: string
    displayName: string
}

export interface RaisedHand {
    userId: string
    displayName: string
    raisedAt: string
}

export type ClassroomConnectionState = 'connecting' | 'connected' | 'reconnecting' | 'lost'
