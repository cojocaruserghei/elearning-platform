import { useMutation, useQueryClient } from '@tanstack/react-query'

import { catalogQueryKeys } from '../../catalog/hooks/use-catalog-courses'
import { invitationKeys } from '../../invitations/api/invitations-api'
import { enrollmentsApi } from '../api/enrollments-api'
import { enrollmentsQueryKeys } from './use-my-course-enrollment'

/** `invitationToken` comes from an invitation link (008 US2). */
export interface EnrollInput {
    courseId: string
    invitationToken?: string | null
}

export function useEnrollInCourse() {
    const queryClient = useQueryClient()

    return useMutation({
        mutationFn: ({ courseId, invitationToken }: EnrollInput) =>
            enrollmentsApi.enrollInCourse(courseId, invitationToken),

        onSuccess: (enrollment, { courseId }) => {
            queryClient.setQueryData(enrollmentsQueryKeys.myCourseEnrollment(courseId), enrollment)
            void queryClient.invalidateQueries({ queryKey: catalogQueryKeys.detail(courseId) })
            // An invitation may have been accepted (008 research R3).
            void queryClient.invalidateQueries({ queryKey: invitationKeys.mine() })
        },
    })
}
