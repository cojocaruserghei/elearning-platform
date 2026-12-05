import { apiClient } from '../../../lib/api-client'

import type {
    LoginRequest,
    RefreshTokenRequest,
    RegisterRequest,
    TokenResponse,
} from '../types'

export const authApi = {
    login(request: LoginRequest): Promise<TokenResponse> {
        return apiClient.post<TokenResponse>(
            '/api/identity/login',
            request,
        )
    },

    /** Registration also logs the user in (005 FR-001a). */
    register(request: RegisterRequest): Promise<TokenResponse> {
        return apiClient.post<TokenResponse>(
            '/api/identity/register',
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
