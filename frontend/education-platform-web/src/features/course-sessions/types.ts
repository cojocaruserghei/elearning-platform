export type CourseSessionStatus = 'Scheduled' | 'Live' | 'Completed' | 'Cancelled'

/** One session from GET /api/courses/{courseId}/sessions (007 contract, Sessions). */
export interface CourseSession {
    id: string
    courseId: string
    title: string
    description: string | null
    startsAt: string
    endsAt: string
    status: CourseSessionStatus
    createdAt: string
    updatedAt: string
    /** 017: set once the session was started. */
    classroomId?: string | null
    /** 017: true when the session's classroom has at least one chat message. */
    hasChat?: boolean
}

export interface GetCourseSessionsResponse {
    sessions: CourseSession[]
}

/** POST /api/courses/{courseId}/sessions. Times are UTC ISO strings (FR-008). */
export interface CreateSessionRequest {
    title: string
    description: string | null
    startsAt: string
    endsAt: string
}

/** PUT /api/courses/{courseId}/sessions/{sessionId}. */
export interface UpdateSessionDetailsRequest {
    title: string
    description: string | null
}

/** PUT .../schedule. */
export interface RescheduleSessionRequest {
    startsAt: string
    endsAt: string
    reason: string
}
