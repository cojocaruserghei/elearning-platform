import { apiClient } from '../../../lib/api-client'

import type { ListTeachersParams, TeacherListResponse } from '../types'

export const usersApi = {
    listTeachers({ search, page = 1, pageSize = 20 }: ListTeachersParams = {}): Promise<TeacherListResponse> {
        const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) })

        if (search?.trim()) {
            params.set('search', search.trim())
        }

        return apiClient.get<TeacherListResponse>(`/api/users/teachers?${params}`)
    },
}
