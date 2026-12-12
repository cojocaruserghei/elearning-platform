import { useQuery } from '@tanstack/react-query'

import { adminDashboardApi, adminDashboardQueryKeys, adminDashboardStaleTime } from '../api/admin-dashboard-api'

export function useCourseEnrollmentStats() {
    return useQuery({
        queryKey: adminDashboardQueryKeys.courseEnrollments(),
        queryFn: () => adminDashboardApi.getCourseEnrollmentStats(),
        staleTime: adminDashboardStaleTime,
    })
}
