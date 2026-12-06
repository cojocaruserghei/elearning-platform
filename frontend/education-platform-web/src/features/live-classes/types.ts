// 016 contracts/live-sessions-api.md and contracts/classroom-watch-api.md.

export interface LiveSession {
    sessionId: string
    courseId: string
    courseTitle: string
    sessionTitle: string
    teacherId: string
    teacherDisplayName: string | null
    scheduledStartsAt: string
    scheduledEndsAt: string
    startedAt: string
    liveClassroomId: string
}

export interface LiveSessionsResponse {
    items: LiveSession[]
    page: number
    pageSize: number
    totalCount: number
    totalPages: number
}

/** The hidden observer's pass. Never logged or stored beyond the connection. */
export interface WatchClassroomResponse {
    serverUrl: string
    accessToken: string
    expiresAt: string
    classroomId: string
    courseId: string
    sessionId: string
    courseTitle: string
    sessionTitle: string
    startedAt: string
}

export interface ClassroomMessage {
    id: string
    senderId: string
    senderDisplayName: string
    content: string
    sentAt: string
}

export interface ClassroomMessagesPage {
    items: ClassroomMessage[]
    totalCount: number
    pageNumber: number
    pageSize: number
    totalPages: number
}
