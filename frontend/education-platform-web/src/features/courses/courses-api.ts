import { apiClient } from '../../lib/api-client'

import type {
    GetCoursesParams,
    GetCoursesResponse,
} from './types'

export const coursesApi = {
    getCourses: (params: GetCoursesParams = {}) => {
        const query = new URLSearchParams({
            pageNumber: String(params.pageNumber ?? 1),
            pageSize: String(params.pageSize ?? 10),
        })

        return apiClient.get<GetCoursesResponse>(
            `/api/courses?${query.toString()}`,
        )
    },
}
