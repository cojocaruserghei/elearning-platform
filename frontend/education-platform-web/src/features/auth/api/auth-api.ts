import { apiClient } from '../../../lib/api-client'

import type {
    LoginRequest,
    RefreshTokenRequest,
    TokenResponse,
} from '../types'

export const authApi = {
    login(request: LoginRequest): Promise<TokenResponse> {
        return apiClient.post<TokenResponse>(
            '/api/identity/login',
            request,
        )
    },

    refresh(request: RefreshTokenRequest): Promise<TokenResponse> {
        return apiClient.post<TokenResponse>(
            '/api/identity/refresh',
            request,
        )
    },
}
