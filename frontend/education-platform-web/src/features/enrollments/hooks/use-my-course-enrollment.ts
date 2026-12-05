import { useQuery } from '@tanstack/react-query'

import { enrollmentsApi } from '../api/enrollments-api'

export const enrollmentsQueryKeys = {
    all: ['enrollments'] as const,

    myCourseEnrollment: (courseId: string) =>
        [...enrollmentsQueryKeys.all, 'me', courseId] as const,
}

export function useMyCourseEnrollment(courseId: string, enabled: boolean) {
    return useQuery({
        queryKey: enrollmentsQueryKeys.myCourseEnrollment(courseId),
        queryFn: () => enrollmentsApi.getMyCourseEnrollment(courseId),
        enabled: enabled && Boolean(courseId),
        retry: false,
    })
}
