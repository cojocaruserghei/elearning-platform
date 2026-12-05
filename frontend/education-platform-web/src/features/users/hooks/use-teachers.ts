import { keepPreviousData, useQuery } from '@tanstack/react-query'

import { usersApi } from '../api/users-api'
import type { ListTeachersParams } from '../types'

export const usersQueryKeys = {
    all: ['users'] as const,

    teachers: (params: ListTeachersParams) =>
        [...usersQueryKeys.all, 'teachers', params] as const,
}

/** Active teachers for the Admin's picker (007 FR-010). Only call it for Admins. */
export function useTeachers(search: string, enabled: boolean) {
    const params = { search: search.trim(), page: 1, pageSize: 20 }

    return useQuery({
        queryKey: usersQueryKeys.teachers(params),
        queryFn: () => usersApi.listTeachers(params),
        placeholderData: keepPreviousData,
        enabled,
    })
}
