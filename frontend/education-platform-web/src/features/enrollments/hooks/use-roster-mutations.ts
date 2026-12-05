import { useMutation, useQueryClient } from '@tanstack/react-query'

import { coursesQueryKeys } from '../../courses/hooks/use-courses'
import { shouldRefetchCourse } from '../../../lib/problem-messages'
import { enrollmentsApi } from '../api/enrollments-api'
import { enrollmentsQueryKeys } from './use-my-course-enrollment'

export type RosterCommand = { kind: 'remove' | 'liftBlock'; studentId: string }

/** Remove a student or lift a removal's block (007 US5). Both refresh every page of the roster. */
export function useRosterCommand(courseId: string) {
    const queryClient = useQueryClient()

    return useMutation({
        mutationFn: ({ kind, studentId }: RosterCommand) => kind === 'remove'
            ? enrollmentsApi.removeStudent(courseId, studentId)
            : enrollmentsApi.liftEnrollmentBlock(courseId, studentId),
        onSuccess: () => queryClient.invalidateQueries({ queryKey: enrollmentsQueryKeys.rosters(courseId) }),
        onError: error => {
            if (shouldRefetchCourse(error)) {
                void queryClient.invalidateQueries({ queryKey: coursesQueryKeys.detail(courseId) })
                void queryClient.invalidateQueries({ queryKey: enrollmentsQueryKeys.rosters(courseId) })
            }
        },
    })
}
