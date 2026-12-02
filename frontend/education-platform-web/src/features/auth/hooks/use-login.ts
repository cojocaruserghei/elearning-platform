
import { useMutation } from '@tanstack/react-query'

import { authApi } from '../api/auth-api'
import { tokenStorage } from '../token-storage'
import type { LoginRequest } from '../types'
import {queryClient} from "../../../lib/query-client.ts";

export function useLogin() {
    return useMutation({
        mutationFn: (request: LoginRequest) =>
            authApi.login(request),

        onSuccess: (tokens) => {
            queryClient.removeQueries()
            tokenStorage.save(tokens)
        },
    })
}
