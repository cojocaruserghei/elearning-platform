// Spec 013 contracts/recordings-api.md.

export type RecordingStatus = 'Recording' | 'Processing' | 'Ready' | 'Failed'

export interface RecordingListItem {
    id: string
    sessionId: string
    sessionTitle: string
    status: RecordingStatus
    startedAt: string
    endedAt: string | null
    durationSeconds: number | null
}

export interface CourseRecordingsResponse {
    recordings: RecordingListItem[]
}

export interface RecordingDetail extends RecordingListItem {
    courseId: string
    courseTitle: string
}

export interface RecordingPlayback {
    /** Absolute; carries a short-lived token. Never logged. */
    playlistUrl: string
    expiresAt: string
    /** The chat time base (research R9). */
    startedAt: string
}

export interface RecordingChatMessage {
    id: string
    senderDisplayName: string
    content: string
    sentAt: string
    offsetMs: number
}

export interface RecordingChat {
    startedAt: string
    messages: RecordingChatMessage[]
}
