export interface LoginRequest {
    email: string
    password: string
}

export interface RegisterRequest {
    email: string
    password: string
    displayName?: string
    /** 014 research R8: the UI language at sign-up. */
    preferredLanguage?: 'en' | 'ro' | 'ru'
}

export interface TokenResponse {
    tokenType: string
    accessToken: string
    expiresIn: number
    /** No longer sent since 005 moved it to an HttpOnly cookie; kept optional until 005 T040's client change. */
    refreshToken?: string
}

export interface RefreshTokenRequest {
    refreshToken: string
}

export interface CurrentUser {
    id: string
    email: string
    userName: string
    displayName: string | null
    emailConfirmed: boolean
    roles: string[]
    /** 014: signed, valid for an hour; null when the user has no avatar. */
    avatarUrl?: string | null
    /** 014: applied to the UI after sign-in when set. */
    preferredLanguage?: 'en' | 'ro' | 'ru' | null
}
