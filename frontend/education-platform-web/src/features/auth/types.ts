export interface LoginRequest {
    email: string
    password: string
}

export interface TokenResponse {
    tokenType: string
    accessToken: string
    expiresIn: number
    refreshToken: string
}

export interface RefreshTokenRequest {
    refreshToken: string
}

export interface CurrentUser {
    userId: string
    isAuthenticated: boolean
    roles: string[]
}
