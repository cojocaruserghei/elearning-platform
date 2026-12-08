import { keepPreviousData, useQuery } from '@tanstack/react-query'

import { studentsApi } from '../api/students-api'
import type { MyStudentsParams } from '../types'

export const studentsQueryKeys = {
    all: ['my-students'] as const,
    list: (params: MyStudentsParams) => [...studentsQueryKeys.all, params] as const,
}

/** The teacher's Students page (018 US4). The previous page stays shown while the next one loads. */
export function useMyStudents(params: MyStudentsParams) {
    return useQuery({
        queryKey: studentsQueryKeys.list(params),
        queryFn: () => studentsApi.list(params),
        placeholderData: keepPreviousData,
    })
}
