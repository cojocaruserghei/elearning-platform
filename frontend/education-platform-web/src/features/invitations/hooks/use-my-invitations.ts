import { useQuery } from '@tanstack/react-query'

import { useCurrentUser } from '../../auth/hooks/use-current-user'
import { invitationKeys, invitationsApi } from '../api/invitations-api'

/** The signed-in student's usable invitations (008 US3). Other roles don't ask. */
export function useMyInvitations() {
    const { data: currentUser } = useCurrentUser()
    const isStudent = currentUser?.roles.includes('Student') ?? false

    const query = useQuery({
        queryKey: invitationKeys.mine(),
        queryFn: () => invitationsApi.getMyInvitations(),
        select: data => data.items,
        enabled: isStudent,
    })

    return { ...query, isStudent }
}
