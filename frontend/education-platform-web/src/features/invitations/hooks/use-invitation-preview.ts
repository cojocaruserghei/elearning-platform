import { useQuery } from '@tanstack/react-query'

import { invitationKeys, invitationsApi } from '../api/invitations-api'

/** What an invitation link is for, before signing in (008 US2, research R10). */
export function useInvitationPreview(token: string | null) {
    return useQuery({
        queryKey: invitationKeys.preview(token ?? ''),
        queryFn: () => invitationsApi.getInvitationPreview(token!),
        enabled: Boolean(token),
        retry: false,
        staleTime: 60 * 1000,
    })
}
