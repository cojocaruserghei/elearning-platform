import { apiClient } from '../../../lib/api-client'

import type {
    GetCoursesParams,
    GetCoursesResponse,
    Course,
} from '../types'

export const coursesApi = {
    getCourses(params: GetCoursesParams = {}): Promise<GetCoursesResponse> {
        const searchParams = new URLSearchParams()

        if (params.pageNumber !== undefined) {
            searchParams.set('pageNumber', String(params.pageNumber))
        }

        if (params.pageSize !== undefined) {
            searchParams.set('pageSize', String(params.pageSize))
        }

        const query = searchParams.toString()

        return apiClient.get<GetCoursesResponse>(
            `/api/courses${query ? `?${query}` : ''}`,
        )
    },

    getCourseById(id: string): Promise<Course> {
        return apiClient.get<Course>(
            `/api/courses/${id}`,
        )
    },
}
