import { useQuery } from '@tanstack/react-query'

import { currentUserApi } from '../api/current-user-api'

export const currentUserQueryKeys = {
    all: ['current-user'] as const,
    detail: () => [...currentUserQueryKeys.all, 'me'] as const,
}

export function useCurrentUser() {
    return useQuery({
        queryKey: currentUserQueryKeys.detail(),
        queryFn: () => currentUserApi.getCurrentUser(),
        staleTime: 5 * 60 * 1000,
        retry: false,
    })
}
