import { apiClient } from '../../../lib/api-client'

import type {
    ClassroomMessagesPage,
    LiveSessionsResponse,
    WatchClassroomResponse,
} from '../types'

export const LIVE_SESSIONS_PAGE_SIZE = 20

export const liveClassesApi = {
    listLiveSessions(page: number, pageSize = LIVE_SESSIONS_PAGE_SIZE): Promise<LiveSessionsResponse> {
        const searchParams = new URLSearchParams({ page: String(page), pageSize: String(pageSize) })

        return apiClient.get<LiveSessionsResponse>(`/api/course-sessions/live?${searchParams.toString()}`)
    },

    completeSession(courseId: string, sessionId: string): Promise<void> {
        return apiClient.post<void>(`/api/courses/${courseId}/sessions/${sessionId}/complete`)
    },

    watchClassroom(classroomId: string): Promise<WatchClassroomResponse> {
        return apiClient.post<WatchClassroomResponse>(`/api/classrooms/${classroomId}/watch`)
    },

    listClassroomMessages(classroomId: string, pageNumber: number, pageSize: number): Promise<ClassroomMessagesPage> {
        const searchParams = new URLSearchParams({ pageNumber: String(pageNumber), pageSize: String(pageSize) })

        return apiClient.get<ClassroomMessagesPage>(`/api/classrooms/${classroomId}/messages?${searchParams.toString()}`)
    },
}
