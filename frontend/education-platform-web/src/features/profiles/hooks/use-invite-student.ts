import { useMutation, useQueryClient } from '@tanstack/react-query'

import { invitationKeys, invitationsApi } from '../../invitations/api/invitations-api'

/** Invites one student to a course with 008's endpoint (014 US3). */
export function useSendInvitationToStudent(studentId: string) {
    const queryClient = useQueryClient()

    return useMutation({
        mutationFn: (courseId: string) => invitationsApi.sendInvitations(courseId, { studentIds: [studentId], emails: [] }),
        onSuccess: (_, courseId) => queryClient.invalidateQueries({ queryKey: invitationKeys.courseLists(courseId) }),
    })
}
