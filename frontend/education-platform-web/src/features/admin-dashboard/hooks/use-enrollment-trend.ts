import { keepPreviousData, useQuery } from '@tanstack/react-query'

import { adminDashboardApi, adminDashboardQueryKeys, adminDashboardStaleTime } from '../api/admin-dashboard-api'
import type { TrendRange } from '../types'

/** The trend in the browser's time zone. The previous range stays on screen while the next one loads. */
export function useEnrollmentTrend(range: TrendRange) {
    const timeZone = Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC'

    return useQuery({
        queryKey: adminDashboardQueryKeys.trend(range, timeZone),
        queryFn: () => adminDashboardApi.getEnrollmentTrend(range, timeZone),
        staleTime: adminDashboardStaleTime,
        placeholderData: keepPreviousData,
    })
}
