import { apiClient } from '../../../lib/api-client'

import type { GetMySessionsResponse } from '../types'

/** The schedule asks only for sessions that can still happen (010 contracts/schedule-page.md, Data). */
export const UPCOMING_STATUSES = ['Scheduled', 'Live'] as const

export const scheduleKeys = {
    all: ['me', 'course-sessions'] as const,

    range: (from: string, to: string) => [...scheduleKeys.all, from, to] as const,
}

/** `GET /api/me/course-sessions` (010 contracts/my-course-sessions-api.md). */
export const scheduleApi = {
    getMySessions(from: string, to: string): Promise<GetMySessionsResponse> {
        const query = new URLSearchParams({ from, to })

        for (const status of UPCOMING_STATUSES) {
            query.append('status', status)
        }

        return apiClient.get<GetMySessionsResponse>(`/api/me/course-sessions?${query.toString()}`)
    },
}
