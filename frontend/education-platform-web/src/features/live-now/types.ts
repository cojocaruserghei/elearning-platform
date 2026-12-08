/** 018 contracts/live-now-api.md. */
export interface LiveNowLiveItem {
    sessionId: string
    courseId: string
    courseTitle: string
    sessionTitle: string
    startsAt: string
    endsAt: string
    startedAt: string
    liveClassroomId: string
    isTeaching: boolean
}

export interface LiveNowUpcomingItem {
    sessionId: string
    courseId: string
    courseTitle: string
    sessionTitle: string
    startsAt: string
    endsAt: string
    /** From when the teacher may start it (003 FR-005a); the server still decides. */
    startWindowOpensAt: string
    isTeaching: boolean
}

export interface LiveNowResponse {
    /** Server time the lists were chosen with; for information only (the UI uses the browser's clock). */
    serverNow: string
    live: LiveNowLiveItem[]
    upcoming: LiveNowUpcomingItem[]
}
