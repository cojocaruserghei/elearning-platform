import type { CourseSessionStatus } from '../course-sessions/types'

/** One item of GET /api/me/course-sessions (spec 010 contracts/my-course-sessions-api.md). */
export interface MySession {
    id: string
    courseId: string
    courseTitle: string
    teacherDisplayName: string
    title: string
    description: string | null
    /** ISO 8601, UTC. */
    startsAt: string
    /** ISO 8601, UTC. */
    endsAt: string
    status: CourseSessionStatus
    /** Set only while the session is Live and its classroom is Open. */
    liveClassroomId: string | null
    /** The caller teaches this session's course (010 research R2). */
    isTeaching: boolean
}

export interface GetMySessionsResponse {
    sessions: MySession[]
}

export type ScheduleView = 'month' | 'week'
