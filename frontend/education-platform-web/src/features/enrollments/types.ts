// Mirrors EnrollmentResponse from 002, with isBlocked added by 006 (contracts/catalog-api.md).

export type EnrollmentStatus = 'Active' | 'Withdrawn'

export interface Enrollment {
    id: string
    courseId: string
    studentId: string
    status: EnrollmentStatus
    enrolledAt: string
    withdrawnAt: string | null
    isBlocked: boolean
}
