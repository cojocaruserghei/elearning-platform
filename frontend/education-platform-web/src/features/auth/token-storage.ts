import type { TokenResponse } from './types'

const ACCESS_TOKEN_KEY = 'education-platform-access-token'
// Older clients kept a refresh token here; the refresh token now lives only in an HttpOnly cookie (005 FR-006b).
const LEGACY_REFRESH_TOKEN_KEY = 'education-platform-refresh-token'

export const tokenStorage = {
    save(tokens: TokenResponse): void {
        localStorage.setItem(ACCESS_TOKEN_KEY, tokens.accessToken)
        localStorage.removeItem(LEGACY_REFRESH_TOKEN_KEY)
    },

    getAccessToken(): string | null {
        return localStorage.getItem(ACCESS_TOKEN_KEY)
    },

    clear(): void {
        localStorage.removeItem(ACCESS_TOKEN_KEY)
        localStorage.removeItem(LEGACY_REFRESH_TOKEN_KEY)
    },
}
