import { useQuery } from '@tanstack/react-query'
import { useRef } from 'react'

import { profileApi } from '../api/profile-api'
import type { MyProfile } from '../types'

export const profileQueryKeys = {
    all: ['profiles'] as const,
    mine: () => [...profileQueryKeys.all, 'me'] as const,
    user: (userId: string) => [...profileQueryKeys.all, 'user', userId] as const,
}

/** Poll every 2 s while the avatar is scanned, for at most 2 minutes (contracts/profiles-ui.md). */
export const AVATAR_POLL_INTERVAL_MS = 2000
export const AVATAR_POLL_LIMIT_MS = 2 * 60 * 1000

/** The refetch interval for a profile first seen Pending at `pendingSince`. */
export function avatarPollInterval(
    profile: MyProfile | undefined,
    pendingSince: number,
    now: number = Date.now(),
): number | false {
    if (profile?.avatarStatus !== 'Pending') {
        return false
    }

    return now - pendingSince < AVATAR_POLL_LIMIT_MS ? AVATAR_POLL_INTERVAL_MS : false
}

/** The caller's own profile (014 US1). Polls while a new avatar is `Pending`. */
export function useMyProfile() {
    const pendingSince = useRef<number | null>(null)

    return useQuery({
        queryKey: profileQueryKeys.mine(),
        queryFn: () => profileApi.getMyProfile(),
        refetchInterval: query => {
            const profile = query.state.data

            if (profile?.avatarStatus !== 'Pending') {
                pendingSince.current = null
                return false
            }

            pendingSince.current ??= Date.now()
            return avatarPollInterval(profile, pendingSince.current)
        },
    })
}
