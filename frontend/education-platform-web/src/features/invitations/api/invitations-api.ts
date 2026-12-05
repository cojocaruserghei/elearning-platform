import { ApiError, apiClient } from '../../../lib/api-client'

import type {
    CourseInvitationListResponse,
    InvitationPreview,
    InvitationStatus,
    MyInvitationsResponse,
    SendInvitationsRequest,
    SendInvitationsResponse,
    StudentSearchResponse,
} from '../types'

export const invitationKeys = {
    all: ['invitations'] as const,

    studentSearch: (search: string) => [...invitationKeys.all, 'student-search', search] as const,

    courseLists: (courseId: string) => [...invitationKeys.all, 'course', courseId] as const,

    courseList: (courseId: string, status: InvitationStatus | null, pageNumber: number) =>
        [...invitationKeys.courseLists(courseId), status ?? 'all', pageNumber] as const,

    mine: () => [...invitationKeys.all, 'me'] as const,

    preview: (token: string) => [...invitationKeys.all, 'preview', token] as const,
}

function course(courseId: string): string {
    return `/api/courses/${encodeURIComponent(courseId)}/invitations`
}

/** One function per endpoint of the 008 contract. */
export const invitationsApi = {
    searchStudents(search: string, page = 1, pageSize = 20): Promise<StudentSearchResponse> {
        const params = new URLSearchParams({ search, page: String(page), pageSize: String(pageSize) })

        return apiClient.get<StudentSearchResponse>(`/api/students?${params}`)
    },

    sendInvitations(courseId: string, request: SendInvitationsRequest): Promise<SendInvitationsResponse> {
        return apiClient.post<SendInvitationsResponse>(course(courseId), request)
    },

    getCourseInvitations(
        courseId: string,
        status: InvitationStatus | null,
        page: number,
        pageSize: number,
    ): Promise<CourseInvitationListResponse> {
        const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) })

        if (status) {
            params.set('status', status)
        }

        return apiClient.get<CourseInvitationListResponse>(`${course(courseId)}?${params}`)
    },

    revokeInvitation(courseId: string, invitationId: string): Promise<void> {
        return apiClient.post<void>(`${course(courseId)}/${encodeURIComponent(invitationId)}/revoke`)
    },

    getMyInvitations(): Promise<MyInvitationsResponse> {
        return apiClient.get<MyInvitationsResponse>('/api/me/invitations')
    },

    declineInvitation(invitationId: string): Promise<void> {
        return apiClient.post<void>(`/api/me/invitations/${encodeURIComponent(invitationId)}/decline`)
    },

    /** The anonymous preview, or null for an unknown or malformed token (404). */
    async getInvitationPreview(token: string): Promise<InvitationPreview | null> {
        try {
            return await apiClient.get<InvitationPreview>(`/api/invitations/${encodeURIComponent(token)}`)
        } catch (error) {
            if (error instanceof ApiError && error.status === 404) {
                return null
            }

            throw error
        }
    },
}
