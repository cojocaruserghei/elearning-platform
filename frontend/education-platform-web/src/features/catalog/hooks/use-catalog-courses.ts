import { keepPreviousData, useQuery } from '@tanstack/react-query'

import { ApiError } from '../../../lib/api-client'
import { catalogApi } from '../api/catalog-api'
import type { CatalogListParams } from '../types'

export const catalogQueryKeys = {
    all: ['catalog'] as const,

    lists: () => [...catalogQueryKeys.all, 'list'] as const,

    list: (params: CatalogListParams) =>
        [...catalogQueryKeys.lists(), params] as const,

    details: () => [...catalogQueryKeys.all, 'detail'] as const,

    detail: (id: string) =>
        [...catalogQueryKeys.details(), id] as const,
}

/** Retry network errors once, but never a 404 or a 429: retrying only makes those worse. */
export function shouldRetryCatalogRequest(failureCount: number, error: unknown): boolean {
    if (error instanceof ApiError && (error.status === 404 || error.status === 429)) {
        return false
    }

    return failureCount < 1
}

export function useCatalogCourses(params: CatalogListParams) {
    return useQuery({
        queryKey: catalogQueryKeys.list(params),
        queryFn: () => catalogApi.getCatalogCourses(params),
        placeholderData: keepPreviousData,
        retry: shouldRetryCatalogRequest,
    })
}
