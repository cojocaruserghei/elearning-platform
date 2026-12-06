export type CourseStatus = 'Draft' | 'Published' | 'Archived'

export interface Course {
    id: string
    title: string
    description: string | null
    teacherId: string
    // 016 FR-004: on list items; null when the teacher has no display name.
    teacherDisplayName?: string | null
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
    // 016 contracts/courses-list-api.md: optional filters; empty values are not sent.
    search?: string
    status?: CourseStatus
    teacherId?: string
}

/** The body of POST /api/courses (007 contract). Teachers leave `teacherId` out. */
export interface CreateCourseRequest {
    title: string
    description: string | null
    teacherId?: string
}

/** The body of PUT /api/courses/{id}. */
export interface UpdateCourseRequest {
    title: string
    description: string | null
}

/** The course form as the user edits it (data-model.md CourseFormValues). */
export interface CourseFormValues {
    title: string
    description: string
    teacherId: string | null
}

export const COURSE_TITLE_MAX_LENGTH = 200
export const COURSE_DESCRIPTION_MAX_LENGTH = 4000
