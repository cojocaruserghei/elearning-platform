/** One teacher in the Admin's picker (007 contract, GET /api/users/teachers). */
export interface TeacherOption {
    id: string
    displayName: string
}

export interface TeacherListResponse {
    items: TeacherOption[]
    totalCount: number
    pageNumber: number
    pageSize: number
    totalPages: number
}

export interface ListTeachersParams {
    search?: string
    page?: number
    pageSize?: number
}

export type UserRoleName = 'Admin' | 'Teacher' | 'Student'

/** A user as Admins see it (005 contract; 014 adds avatarUrl and createdAt). */
export interface UserSummary {
    id: string
    email: string
    userName: string
    displayName: string
    emailConfirmed: boolean
    isActive: boolean
    lockoutEnd: string | null
    roles: string[]
    avatarUrl: string | null
    createdAt: string
}

/** GET /api/users. */
export interface UserListResponse {
    items: UserSummary[]
    page: number
    pageSize: number
    totalCount: number
    totalPages: number
}

export type UserStatusFilter = '' | 'active' | 'inactive'

export interface ListUsersParams {
    search?: string
    role?: UserRoleName | ''
    status?: UserStatusFilter
    page?: number
    pageSize?: number
}
