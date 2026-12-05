import { useQuery } from '@tanstack/react-query'

import { currentUserApi } from '../api/current-user-api'

export const currentUserQueryKeys = {
    all: ['current-user'] as const,
    detail: () => [...currentUserQueryKeys.all, 'me'] as const,
}

interface UseCurrentUserOptions {
    /** Set to false on public pages when nobody is signed in, so no request is made. */
    enabled?: boolean
}

export function useCurrentUser({ enabled = true }: UseCurrentUserOptions = {}) {
    return useQuery({
        queryKey: currentUserQueryKeys.detail(),
        queryFn: () => currentUserApi.getCurrentUser(),
        staleTime: 5 * 60 * 1000,
        retry: false,
        enabled,
    })
}
