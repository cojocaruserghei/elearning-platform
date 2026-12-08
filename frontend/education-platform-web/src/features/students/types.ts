// 018 contracts/teacher-students-api.md.

export type StudentStatusFilter = 'all' | 'enrolled' | 'left'

export interface TeacherStudentCourse {
    courseId: string
    courseTitle: string
    courseStatus: string
    enrollmentStatus: 'Active' | 'Withdrawn'
    enrolledAt: string
    withdrawnAt: string | null
    wasRemoved: boolean
}

export interface TeacherStudent {
    studentId: string
    displayName: string
    /** Null for teachers (014 FR-005). */
    email: string | null
    avatarUrl: string | null
    isActive: boolean
    firstEnrolledAt: string
    courses: TeacherStudentCourse[]
}

export interface TeacherCourseOption {
    courseId: string
    title: string
    status: string
}

export interface MyStudentsResponse {
    items: TeacherStudent[]
    courses: TeacherCourseOption[]
    page: number
    pageSize: number
    totalCount: number
    totalPages: number
}

export interface MyStudentsParams {
    search?: string
    courseId?: string
    status?: StudentStatusFilter
    page?: number
    pageSize?: number
}
