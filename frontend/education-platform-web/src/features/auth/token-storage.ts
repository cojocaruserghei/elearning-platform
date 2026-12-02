import type { TokenResponse } from './types'

const ACCESS_TOKEN_KEY = 'education-platform-access-token'
const REFRESH_TOKEN_KEY = 'education-platform-refresh-token'

export const tokenStorage = {
    save(tokens: TokenResponse): void {
        localStorage.setItem(ACCESS_TOKEN_KEY, tokens.accessToken)
        localStorage.setItem(REFRESH_TOKEN_KEY, tokens.refreshToken)
    },

    getAccessToken(): string | null {
        return localStorage.getItem(ACCESS_TOKEN_KEY)
    },

    getRefreshToken(): string | null {
        return localStorage.getItem(REFRESH_TOKEN_KEY)
    },

    clear(): void {
        localStorage.removeItem(ACCESS_TOKEN_KEY)
        localStorage.removeItem(REFRESH_TOKEN_KEY)
    },
}
