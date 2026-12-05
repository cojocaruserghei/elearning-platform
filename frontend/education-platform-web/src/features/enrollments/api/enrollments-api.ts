import { ApiError, apiClient } from '../../../lib/api-client'

import type { CourseRosterResponse, Enrollment } from '../types'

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

    /**
     * 002's enroll step: POST /api/courses/{id}/enrollments. An invitation link's token (008) goes in
     * the body; without one the body stays empty, as before.
     */
    enrollInCourse(courseId: string, invitationToken?: string | null): Promise<Enrollment> {
        return apiClient.post<Enrollment>(
            `/api/courses/${encodeURIComponent(courseId)}/enrollments`,
            invitationToken ? { invitationToken } : undefined,
        )
    },

    // 007 US5: the roster and the staff actions (contract, Roster).
    getCourseRoster(courseId: string, pageNumber: number, pageSize: number): Promise<CourseRosterResponse> {
        const params = new URLSearchParams({ pageNumber: String(pageNumber), pageSize: String(pageSize) })

        return apiClient.get<CourseRosterResponse>(
            `/api/courses/${encodeURIComponent(courseId)}/enrollments?${params}`,
        )
    },

    removeStudent(courseId: string, studentId: string): Promise<void> {
        return apiClient.delete<void>(
            `/api/courses/${encodeURIComponent(courseId)}/enrollments/${encodeURIComponent(studentId)}`,
        )
    },

    liftEnrollmentBlock(courseId: string, studentId: string): Promise<void> {
        return apiClient.post<void>(
            `/api/courses/${encodeURIComponent(courseId)}/enrollments/${encodeURIComponent(studentId)}/unblock`,
        )
    },
}
