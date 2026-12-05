import { useMutation } from '@tanstack/react-query'

import { authApi } from '../api/auth-api'
import { tokenStorage } from '../token-storage'
import type { RegisterRequest } from '../types'
import { queryClient } from '../../../lib/query-client'

export function useRegister() {
    return useMutation({
        mutationFn: (request: RegisterRequest) =>
            authApi.register(request),

        onSuccess: (tokens) => {
            queryClient.removeQueries()
            tokenStorage.save(tokens)
        },
    })
}
