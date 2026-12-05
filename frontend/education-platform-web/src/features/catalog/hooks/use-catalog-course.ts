import { useQuery } from '@tanstack/react-query'

import { catalogApi } from '../api/catalog-api'
import { catalogQueryKeys, shouldRetryCatalogRequest } from './use-catalog-courses'

export function useCatalogCourse(id: string) {
    return useQuery({
        queryKey: catalogQueryKeys.detail(id),
        queryFn: () => catalogApi.getCatalogCourse(id),
        enabled: Boolean(id),
        retry: shouldRetryCatalogRequest,
    })
}
