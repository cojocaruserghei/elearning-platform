import { keepPreviousData, useQuery } from '@tanstack/react-query'

import { invitationKeys, invitationsApi } from '../api/invitations-api'
import type { InvitationStatus } from '../types'

export const INVITATIONS_PAGE_SIZE = 20

/** One page of a course's invitations, optionally of one shown status (008 US4). */
export function useCourseInvitations(courseId: string, status: InvitationStatus | null, pageNumber: number) {
    return useQuery({
        queryKey: invitationKeys.courseList(courseId, status, pageNumber),
        queryFn: () => invitationsApi.getCourseInvitations(courseId, status, pageNumber, INVITATIONS_PAGE_SIZE),
        placeholderData: keepPreviousData,
        enabled: Boolean(courseId),
    })
}
