import { useQuery } from '@tanstack/react-query'

import { authApi } from '../api/auth-api'

export const externalProvidersQueryKey = ['auth', 'external-providers'] as const

/**
 * 023 contracts/ui.md: the configured external sign-in providers, read once per visit. While loading or
 * after an error, callers treat Google as not available.
 */
export function useExternalProviders() {
    return useQuery({
        queryKey: externalProvidersQueryKey,
        queryFn: () => authApi.getExternalProviders(),
        staleTime: Infinity,
        retry: 1,
    })
}
