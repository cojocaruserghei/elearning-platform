import { apiClient } from '../../../lib/api-client'

import type { ClassroomChatPage, ClassroomDetails, JoinClassroomResponse } from '../types'

export const classroomQueryKeys = {
    detail: (classroomId: string) => ['classrooms', classroomId] as const,
}

// 017 contracts/sessions-and-chat-api.md. Never log the join response: it holds the room pass.
export const classroomApi = {
    joinClassroom(classroomId: string): Promise<JoinClassroomResponse> {
        return apiClient.post<JoinClassroomResponse>(`/api/classrooms/${classroomId}/join`)
    },

    getClassroom(classroomId: string): Promise<ClassroomDetails> {
        return apiClient.get<ClassroomDetails>(`/api/classrooms/${classroomId}`)
    },

    getClassroomMessages(classroomId: string, pageNumber: number, pageSize: number): Promise<ClassroomChatPage> {
        const searchParams = new URLSearchParams({ pageNumber: String(pageNumber), pageSize: String(pageSize) })

        return apiClient.get<ClassroomChatPage>(`/api/classrooms/${classroomId}/messages?${searchParams.toString()}`)
    },
}
