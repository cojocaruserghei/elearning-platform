import { apiClient } from '../../../lib/api-client'

import type {
    CourseSession,
    CreateSessionRequest,
    GetCourseSessionsResponse,
    RescheduleSessionRequest,
    UpdateSessionDetailsRequest,
} from '../types'

const sessionPath = (courseId: string, sessionId: string) =>
    `/api/courses/${courseId}/sessions/${sessionId}`

/** 003's session endpoints (007 contract, Sessions). */
export const courseSessionsApi = {
    getCourseSessions(courseId: string): Promise<GetCourseSessionsResponse> {
        return apiClient.get<GetCourseSessionsResponse>(`/api/courses/${courseId}/sessions`)
    },

    createSession(courseId: string, request: CreateSessionRequest): Promise<CourseSession> {
        return apiClient.post<CourseSession>(`/api/courses/${courseId}/sessions`, request)
    },

    updateSessionDetails(courseId: string, sessionId: string, request: UpdateSessionDetailsRequest): Promise<void> {
        return apiClient.put<void>(sessionPath(courseId, sessionId), request)
    },

    rescheduleSession(courseId: string, sessionId: string, request: RescheduleSessionRequest): Promise<void> {
        return apiClient.put<void>(`${sessionPath(courseId, sessionId)}/schedule`, request)
    },

    /** 003 sends the cancel reason in the DELETE body. */
    cancelSession(courseId: string, sessionId: string, reason: string): Promise<void> {
        return apiClient.delete<void>(sessionPath(courseId, sessionId), { reason })
    },

    startSession(courseId: string, sessionId: string): Promise<void> {
        return apiClient.post<void>(`${sessionPath(courseId, sessionId)}/start`)
    },

    completeSession(courseId: string, sessionId: string): Promise<void> {
        return apiClient.post<void>(`${sessionPath(courseId, sessionId)}/complete`)
    },
}
