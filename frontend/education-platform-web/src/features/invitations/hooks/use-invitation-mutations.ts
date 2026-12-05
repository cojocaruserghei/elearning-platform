import { useMutation, useQueryClient } from '@tanstack/react-query'

import { invitationKeys, invitationsApi } from '../api/invitations-api'
import type { SendInvitationsRequest } from '../types'

/** Sends invitations; the course's list is read again (008 US1, US2). */
export function useSendInvitations(courseId: string) {
    const queryClient = useQueryClient()

    return useMutation({
        mutationFn: (request: SendInvitationsRequest) => invitationsApi.sendInvitations(courseId, request),
        onSettled: () => queryClient.invalidateQueries({ queryKey: invitationKeys.courseLists(courseId) }),
    })
}

/** Revokes a Pending invitation (008 US4). */
export function useRevokeInvitation(courseId: string) {
    const queryClient = useQueryClient()

    return useMutation({
        mutationFn: (invitationId: string) => invitationsApi.revokeInvitation(courseId, invitationId),
        onSettled: () => queryClient.invalidateQueries({ queryKey: invitationKeys.courseLists(courseId) }),
    })
}

/** Declines one of the student's invitations for good (008 US3). */
export function useDeclineInvitation() {
    const queryClient = useQueryClient()

    return useMutation({
        mutationFn: (invitationId: string) => invitationsApi.declineInvitation(invitationId),
        onSettled: () => queryClient.invalidateQueries({ queryKey: invitationKeys.mine() }),
    })
}
