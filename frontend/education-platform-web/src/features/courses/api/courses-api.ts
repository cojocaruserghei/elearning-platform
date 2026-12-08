import { apiClient } from '../../../lib/api-client'

import type {
    GetCoursesParams,
    GetCoursesResponse,
    Course,
    CreateCourseRequest,
    UpdateCourseRequest,
} from '../types'

export const coursesApi = {
    getCourses(params: GetCoursesParams = {}): Promise<GetCoursesResponse> {
        const searchParams = new URLSearchParams()

        if (params.pageNumber !== undefined) {
            searchParams.set('pageNumber', String(params.pageNumber))
        }

        if (params.pageSize !== undefined) {
            searchParams.set('pageSize', String(params.pageSize))
        }

        const search = params.search?.trim()

        if (search) {
            searchParams.set('search', search)
        }

        if (params.status) {
            searchParams.set('status', params.status)
        }

        if (params.teacherId) {
            searchParams.set('teacherId', params.teacherId)
        }

        if (params.sort && params.sort !== 'newest') {
            searchParams.set('sort', params.sort)
        }

        const query = searchParams.toString()

        return apiClient.get<GetCoursesResponse>(
            `/api/courses${query ? `?${query}` : ''}`,
        )
    },

    getCourseById(id: string): Promise<Course> {
        return apiClient.get<Course>(
            `/api/courses/${id}`,
        )
    },

    // 007: the course commands (contract, Courses). Each returns the course after the change.
    createCourse(request: CreateCourseRequest): Promise<Course> {
        return apiClient.post<Course>('/api/courses', request)
    },

    updateCourse(id: string, request: UpdateCourseRequest): Promise<Course> {
        return apiClient.put<Course>(`/api/courses/${id}`, request)
    },

    publishCourse(id: string): Promise<Course> {
        return apiClient.post<Course>(`/api/courses/${id}/publish`)
    },

    unpublishCourse(id: string): Promise<Course> {
        return apiClient.post<Course>(`/api/courses/${id}/unpublish`)
    },

    archiveCourse(id: string): Promise<Course> {
        return apiClient.post<Course>(`/api/courses/${id}/archive`)
    },

    restoreCourse(id: string): Promise<Course> {
        return apiClient.post<Course>(`/api/courses/${id}/restore`)
    },

    deleteCourse(id: string): Promise<void> {
        return apiClient.delete<void>(`/api/courses/${id}`)
    },
}
