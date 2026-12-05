import { useQuery } from '@tanstack/react-query'

import { courseSessionsApi } from '../api/course-sessions-api'

export const courseSessionsQueryKeys = {
    all: ['course-sessions'] as const,

    list: (courseId: string) =>
        [...courseSessionsQueryKeys.all, 'list', courseId] as const,
}

export function useCourseSessions(courseId: string, enabled = true) {
    return useQuery({
        queryKey: courseSessionsQueryKeys.list(courseId),
        queryFn: () => courseSessionsApi.getCourseSessions(courseId),
        select: data => data.sessions,
        enabled: enabled && Boolean(courseId),
    })
}
