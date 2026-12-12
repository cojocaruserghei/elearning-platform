import { apiClient } from '../../../lib/api-client'
import type { CourseEnrollmentStats, DashboardSummary, EnrollmentTrend, TrendRange } from '../types'

export const adminDashboardQueryKeys = {
    all: ['admin-dashboard'] as const,
    summary: () => [...adminDashboardQueryKeys.all, 'summary'] as const,
    courseEnrollments: () => [...adminDashboardQueryKeys.all, 'course-enrollments'] as const,
    trend: (range: TrendRange, timeZone: string) => [...adminDashboardQueryKeys.all, 'trend', range, timeZone] as const,
}

/** Figures up to a minute old are fine (028 spec Assumptions); "Refresh" always reads them again. */
export const adminDashboardStaleTime = 60 * 1000

export const adminDashboardApi = {
    getSummary(): Promise<DashboardSummary> {
        return apiClient.get<DashboardSummary>('/api/admin/dashboard/summary')
    },

    getCourseEnrollmentStats(): Promise<CourseEnrollmentStats> {
        return apiClient.get<CourseEnrollmentStats>('/api/admin/dashboard/course-enrollments')
    },

    getEnrollmentTrend(range: TrendRange, timeZone: string): Promise<EnrollmentTrend> {
        const params = new URLSearchParams({ range, timeZone })

        return apiClient.get<EnrollmentTrend>(`/api/admin/dashboard/trend?${params}`)
    },
}
