import { useMutation, useQueryClient } from '@tanstack/react-query'

import { currentUserQueryKeys } from '../../auth/hooks/use-current-user'
import { profileApi } from '../api/profile-api'
import type { ChangePasswordRequest, Language, MyProfile, UpdateMyProfileRequest } from '../types'
import { profileQueryKeys } from './use-my-profile'

function useRefreshProfile() {
    const queryClient = useQueryClient()

    return () => Promise.all([
        queryClient.invalidateQueries({ queryKey: profileQueryKeys.mine() }),
        queryClient.invalidateQueries({ queryKey: currentUserQueryKeys.all }),
    ])
}

/** PUT /api/me/profile; the header and settings read the new values afterwards. */
export function useUpdateMyProfile() {
    const refresh = useRefreshProfile()

    return useMutation({
        mutationFn: (request: UpdateMyProfileRequest) => profileApi.updateMyProfile(request),
        onSuccess: refresh,
    })
}

/** PUT /api/me/avatar. The profile turns Pending at once and is polled until the scan ends. */
export function useUploadAvatar() {
    const queryClient = useQueryClient()
    const refresh = useRefreshProfile()

    return useMutation({
        mutationFn: (file: File) => profileApi.uploadAvatar(file),
        onSuccess: ({ avatarStatus }) => {
            queryClient.setQueryData<MyProfile>(profileQueryKeys.mine(), current =>
                current ? { ...current, avatarStatus } : current)
            return refresh()
        },
    })
}

/** DELETE /api/me/avatar. */
export function useRemoveAvatar() {
    const refresh = useRefreshProfile()

    return useMutation({
        mutationFn: () => profileApi.removeAvatar(),
        onSuccess: refresh,
    })
}

/**
 * Saves a language chosen in the top bar as the preferred language (contracts/profiles-ui.md). The PUT
 * replaces the whole profile, so the current values are read first.
 */
export function useSavePreferredLanguage() {
    const refresh = useRefreshProfile()

    return useMutation({
        mutationFn: async (preferredLanguage: Language) => {
            const profile = await profileApi.getMyProfile()
            await profileApi.updateMyProfile({
                displayName: profile.displayName,
                bio: profile.bio,
                preferredLanguage,
            })
        },
        onSuccess: refresh,
    })
}

/** POST /api/me/password. The server ends the other sessions; this one keeps going. */
export function useChangePassword() {
    return useMutation({
        mutationFn: (request: ChangePasswordRequest) => profileApi.changePassword(request),
    })
}
