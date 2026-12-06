import { apiClient } from '../../../lib/api-client'

import type {
    ListTeachersParams,
    ListUsersParams,
    TeacherListResponse,
    UserListResponse,
    UserSummary,
} from '../types'

function userPath(id: string): string {
    return `/api/users/${encodeURIComponent(id)}`
}

export const usersApi = {
    listTeachers({ search, page = 1, pageSize = 20 }: ListTeachersParams = {}): Promise<TeacherListResponse> {
        const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) })

        if (search?.trim()) {
            params.set('search', search.trim())
        }

        return apiClient.get<TeacherListResponse>(`/api/users/teachers?${params}`)
    },

    // 005 endpoints, used by 014's Users page and profile actions.
    listUsers({ search, role, status, page = 1, pageSize = 20 }: ListUsersParams = {}): Promise<UserListResponse> {
        const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) })

        if (search?.trim()) {
            params.set('search', search.trim())
        }

        if (role) {
            params.set('role', role)
        }

        if (status) {
            params.set('status', status)
        }

        return apiClient.get<UserListResponse>(`/api/users?${params}`)
    },

    updateUserRoles(id: string, roles: string[]): Promise<UserSummary> {
        return apiClient.put<UserSummary>(`${userPath(id)}/roles`, { roles })
    },

    updateUserStatus(id: string, isActive: boolean): Promise<UserSummary> {
        return apiClient.put<UserSummary>(`${userPath(id)}/status`, { isActive })
    },

    unlockUser(id: string): Promise<void> {
        return apiClient.post<void>(`${userPath(id)}/unlock`)
    },
}
