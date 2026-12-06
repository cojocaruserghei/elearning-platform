import { useQuery } from '@tanstack/react-query'

import { materialsApi } from '../api/materials-api'
import type { MaterialsResponse } from '../types'

export const materialsQueryKeys = {
    all: ['materials'] as const,

    list: (courseId: string) => [...materialsQueryKeys.all, courseId] as const,
}

export const PENDING_POLL_MS = 5000

/** True while a material waits for its scan; the list then refetches every 5 seconds (contract item 6). */
export function hasPending(data: MaterialsResponse | undefined): boolean {
    return data?.materials.some(material => material.scanStatus === 'Pending') ?? false
}

export function useMaterials(courseId: string) {
    return useQuery({
        queryKey: materialsQueryKeys.list(courseId),
        queryFn: () => materialsApi.getMaterials(courseId),
        enabled: Boolean(courseId),
        refetchInterval: query => (hasPending(query.state.data) ? PENDING_POLL_MS : false),
    })
}
