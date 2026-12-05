import { useMutation, useQueryClient } from '@tanstack/react-query'

import { catalogQueryKeys } from '../../catalog/hooks/use-catalog-courses'
import { enrollmentsApi } from '../api/enrollments-api'
import { enrollmentsQueryKeys } from './use-my-course-enrollment'

export function useEnrollInCourse() {
    const queryClient = useQueryClient()

    return useMutation({
        mutationFn: (courseId: string) => enrollmentsApi.enrollInCourse(courseId),

        onSuccess: (enrollment, courseId) => {
            queryClient.setQueryData(enrollmentsQueryKeys.myCourseEnrollment(courseId), enrollment)
            void queryClient.invalidateQueries({ queryKey: catalogQueryKeys.detail(courseId) })
        },
    })
}
