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
