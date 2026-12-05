import { keepPreviousData, useQuery } from '@tanstack/react-query'

import { enrollmentsApi } from '../api/enrollments-api'
import { enrollmentsQueryKeys } from './use-my-course-enrollment'

export const ROSTER_PAGE_SIZE = 20

/** A course's roster, one page at a time (007 US5). */
export function useCourseRoster(courseId: string, pageNumber: number) {
    return useQuery({
        queryKey: enrollmentsQueryKeys.roster(courseId, pageNumber),
        queryFn: () => enrollmentsApi.getCourseRoster(courseId, pageNumber, ROSTER_PAGE_SIZE),
        placeholderData: keepPreviousData,
        enabled: Boolean(courseId),
    })
}
