import { apiClient } from '../../../lib/api-client'
import type {
    ChangePasswordRequest,
    MyProfile,
    UpdateMyProfileRequest,
    UploadAvatarResponse,
    UserEnrollmentsResponse,
    UserProfile,
} from '../types'

/** 014 contracts/profiles-api.md. */
export const profileApi = {
    getMyProfile(): Promise<MyProfile> {
        return apiClient.get<MyProfile>('/api/me/profile')
    },

    updateMyProfile(request: UpdateMyProfileRequest): Promise<void> {
        return apiClient.put<void>('/api/me/profile', request)
    },

    uploadAvatar(file: File): Promise<UploadAvatarResponse> {
        const formData = new FormData()
        formData.append('file', file)

        return apiClient.upload<UploadAvatarResponse>('/api/me/avatar', formData, { method: 'PUT' })
    },

    removeAvatar(): Promise<void> {
        return apiClient.delete<void>('/api/me/avatar')
    },

    changePassword(request: ChangePasswordRequest): Promise<void> {
        return apiClient.post<void>('/api/me/password', request)
    },

    getUserProfile(userId: string): Promise<UserProfile> {
        return apiClient.get<UserProfile>(`/api/users/${encodeURIComponent(userId)}/profile`)
    },

    /** 002's GET /api/users/{id}/enrollments, with 014's isBlocked. */
    getUserEnrollments(userId: string, pageNumber: number, pageSize: number): Promise<UserEnrollmentsResponse> {
        const params = new URLSearchParams({ pageNumber: String(pageNumber), pageSize: String(pageSize) })

        return apiClient.get<UserEnrollmentsResponse>(`/api/users/${encodeURIComponent(userId)}/enrollments?${params}`)
    },
}
