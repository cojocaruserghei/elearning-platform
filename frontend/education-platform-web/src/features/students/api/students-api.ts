import { apiClient } from '../../../lib/api-client'
import type { MyStudentsParams, MyStudentsResponse } from '../types'

export const studentsApi = {
    /** 018 US4: the caller's current and former students. */
    list({ search, courseId, status = 'all', page = 1, pageSize = 20 }: MyStudentsParams = {}): Promise<MyStudentsResponse> {
        const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) })

        if (search?.trim()) {
            params.set('search', search.trim())
        }

        if (courseId) {
            params.set('courseId', courseId)
        }

        if (status !== 'all') {
            params.set('status', status)
        }

        return apiClient.get<MyStudentsResponse>(`/api/me/students?${params}`)
    },
}
