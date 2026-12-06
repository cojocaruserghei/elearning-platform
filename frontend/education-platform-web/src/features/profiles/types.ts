/** 014 contracts/profiles-api.md. */
export type AvatarStatus = 'Pending' | 'Clean' | 'Rejected'

export type Language = 'en' | 'ro' | 'ru'

/** GET /api/me/profile. */
export interface MyProfile {
    id: string
    displayName: string
    email: string
    avatarUrl: string | null
    avatarStatus: AvatarStatus | null
    bio: string | null
    preferredLanguage: Language | null
    createdAt: string
    roles: string[]
    isActive: boolean
}

/** PUT /api/me/profile. */
export interface UpdateMyProfileRequest {
    displayName: string
    bio: string | null
    preferredLanguage: Language | null
}

export interface UploadAvatarResponse {
    avatarStatus: AvatarStatus
}

export interface ChangePasswordRequest {
    currentPassword: string
    newPassword: string
}

/** GET /api/users/{id}/profile for the user themself and Admins. */
export interface FullUserProfile {
    view: 'Full'
    id: string
    displayName: string
    email: string
    avatarUrl: string | null
    bio: string | null
    preferredLanguage: Language | null
    createdAt: string
    roles: string[]
    isActive: boolean
}

/** GET /api/users/{id}/profile for a linked teacher: no email, language, date, roles or status (SC-001). */
export interface LimitedUserProfile {
    view: 'Limited'
    id: string
    displayName: string
    avatarUrl: string | null
    bio: string | null
}

export type UserProfile = FullUserProfile | LimitedUserProfile

/** One enrollment of a student, with its course (002 "my enrollments" shape, 014 isBlocked). */
export interface UserEnrollment {
    id: string
    courseId: string
    status: 'Active' | 'Withdrawn'
    enrolledAt: string
    withdrawnAt: string | null
    courseTitle: string
    courseDescription: string | null
    courseStatus: 'Draft' | 'Published' | 'Archived'
    isBlocked: boolean
}

/** GET /api/users/{id}/enrollments. */
export interface UserEnrollmentsResponse {
    items: UserEnrollment[]
    totalCount: number
    pageNumber: number
    pageSize: number
    totalPages: number
}
