import { useQuery } from '@tanstack/react-query'

import { coursesApi } from '../api/courses-api'
import type { GetCoursesParams } from '../types'

export const coursesQueryKeys = {
    all: ['courses'] as const,

    lists: () => [...coursesQueryKeys.all, 'list'] as const,

    list: (params: GetCoursesParams) =>
        [...coursesQueryKeys.lists(), params] as const,
}

export function useCourses(params: GetCoursesParams = {}) {
    return useQuery({
        queryKey: coursesQueryKeys.list(params),
        queryFn: () => coursesApi.getCourses(params),
    })
}
