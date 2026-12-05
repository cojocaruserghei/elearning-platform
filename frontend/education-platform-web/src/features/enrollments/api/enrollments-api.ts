import { ApiError, apiClient } from '../../../lib/api-client'

import type { Enrollment } from '../types'

export const enrollmentsApi = {
    /** The signed-in student's enrollment in one course, or null when there is none (404). */
    async getMyCourseEnrollment(courseId: string): Promise<Enrollment | null> {
        try {
            return await apiClient.get<Enrollment>(
                `/api/courses/${encodeURIComponent(courseId)}/enrollments/me`,
            )
        } catch (error) {
            if (error instanceof ApiError && error.status === 404) {
                return null
            }

            throw error
        }
    },

    /** 002's enroll step: POST /api/courses/{id}/enrollments. */
    enrollInCourse(courseId: string): Promise<Enrollment> {
        return apiClient.post<Enrollment>(
            `/api/courses/${encodeURIComponent(courseId)}/enrollments`,
        )
    },
}
