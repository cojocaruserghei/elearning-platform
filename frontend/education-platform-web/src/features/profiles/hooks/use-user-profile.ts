import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'

import { ApiError } from '../../../lib/api-client'
import { enrollmentsApi } from '../../enrollments/api/enrollments-api'
import { profileApi } from '../api/profile-api'
import { profileQueryKeys } from './use-my-profile'

export const ENROLLMENT_HISTORY_PAGE_SIZE = 10

/** Another user's profile (014 US2, US3). A 404 is not retried: it means "no access" or "no user". */
export function useUserProfile(userId: string) {
    return useQuery({
        queryKey: profileQueryKeys.user(userId),
        queryFn: () => profileApi.getUserProfile(userId),
        enabled: Boolean(userId),
        retry: (failureCount, error) =>
            !(error instanceof ApiError && (error.status === 404 || error.status === 403)) && failureCount < 2,
    })
}

/** A student's enrollments, every course (002 endpoint; 014 FR-010, FR-014). */
export function useUserEnrollments(userId: string, pageNumber: number, pageSize = ENROLLMENT_HISTORY_PAGE_SIZE, enabled = true) {
    return useQuery({
        queryKey: [...profileQueryKeys.user(userId), 'enrollments', pageNumber, pageSize] as const,
        queryFn: () => profileApi.getUserEnrollments(userId, pageNumber, pageSize),
        enabled: Boolean(userId) && enabled,
        placeholderData: keepPreviousData,
    })
}

export type EnrollmentCommand = { kind: 'remove' | 'liftBlock'; courseId: string }

/** Remove from a course or lift a removal's block from the profile page (007 endpoints). */
export function useEnrollmentCommand(userId: string) {
    const queryClient = useQueryClient()

    return useMutation({
        mutationFn: ({ kind, courseId }: EnrollmentCommand) => kind === 'remove'
            ? enrollmentsApi.removeStudent(courseId, userId)
            : enrollmentsApi.liftEnrollmentBlock(courseId, userId),
        onSettled: () => queryClient.invalidateQueries({ queryKey: profileQueryKeys.user(userId) }),
    })
}
