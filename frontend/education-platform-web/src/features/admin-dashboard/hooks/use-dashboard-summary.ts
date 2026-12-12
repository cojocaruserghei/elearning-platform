import { useQuery } from '@tanstack/react-query'

import { adminDashboardApi, adminDashboardQueryKeys, adminDashboardStaleTime } from '../api/admin-dashboard-api'

export function useDashboardSummary() {
    return useQuery({
        queryKey: adminDashboardQueryKeys.summary(),
        queryFn: () => adminDashboardApi.getSummary(),
        staleTime: adminDashboardStaleTime,
    })
}
