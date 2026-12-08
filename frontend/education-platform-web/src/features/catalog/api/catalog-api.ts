import { apiClient } from '../../../lib/api-client'

import type {
    CatalogCourseDetails,
    CatalogCourseList,
    CatalogListParams,
} from '../types'

export const catalogApi = {
    getCatalogCourses({ page, pageSize, search, sort }: CatalogListParams): Promise<CatalogCourseList> {
        const searchParams = new URLSearchParams({
            page: String(page),
            pageSize: String(pageSize),
        })

        const trimmed = search?.trim()

        if (trimmed) {
            searchParams.set('search', trimmed)
        }

        if (sort && sort !== 'next') {
            searchParams.set('sort', sort)
        }

        return apiClient.get<CatalogCourseList>(
            `/api/catalog/courses?${searchParams.toString()}`,
        )
    },

    getCatalogCourse(id: string): Promise<CatalogCourseDetails> {
        return apiClient.get<CatalogCourseDetails>(
            `/api/catalog/courses/${encodeURIComponent(id)}`,
        )
    },
}
