import { apiClient } from '../../../lib/api-client'

import type {
    ExternalProvidersResponse,
    LoginRequest,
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

    /** 023: the configured external sign-in providers; anonymous. */
    getExternalProviders(): Promise<ExternalProvidersResponse> {
        return apiClient.get<ExternalProvidersResponse>('/api/identity/external-providers')
    },

    /** Revokes the refresh token in the cookie and clears the cookie (005 FR-007). */
    logout(): Promise<void> {
        return apiClient.post<void>('/api/identity/logout')
    },
}
