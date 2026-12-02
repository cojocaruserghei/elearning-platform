export type CourseStatus = 'Draft' | 'Published' | 'Archived'

export interface Course {
    id: string
    title: string
    description: string | null
    teacherId: string
    status: CourseStatus
    createdAt: string
    updatedAt: string
}

export interface GetCoursesResponse {
    items: Course[]
    totalCount: number
    pageNumber: number
    pageSize: number
    totalPages: number
}

export interface GetCoursesParams {
    pageNumber?: number
    pageSize?: number
}
