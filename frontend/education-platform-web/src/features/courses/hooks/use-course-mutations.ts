import { useMutation, useQueryClient, type QueryClient } from '@tanstack/react-query'

import { catalogQueryKeys } from '../../catalog/hooks/use-catalog-courses'
import { shouldRefetchCourse } from '../../../lib/problem-messages'
import { coursesApi } from '../api/courses-api'
import type { CreateCourseRequest, UpdateCourseRequest } from '../types'
import { coursesQueryKeys } from './use-courses'

/** A course change can show up in the course lists, the course page and the public catalog (R12). */
function refreshCourses(queryClient: QueryClient) {
    return Promise.all([
        queryClient.invalidateQueries({ queryKey: coursesQueryKeys.all }),
        queryClient.invalidateQueries({ queryKey: catalogQueryKeys.all }),
    ])
}

/** After a 403 or 409 the cached course may be stale, so read it again (spec Edge Cases). */
function refetchAfterFailure(queryClient: QueryClient, courseId: string, error: unknown) {
    if (shouldRefetchCourse(error)) {
        void queryClient.invalidateQueries({ queryKey: coursesQueryKeys.detail(courseId) })
    }
}

export function useCreateCourse() {
    const queryClient = useQueryClient()

    return useMutation({
        mutationFn: (request: CreateCourseRequest) => coursesApi.createCourse(request),
        onSuccess: () => refreshCourses(queryClient),
    })
}

export function useUpdateCourse(courseId: string) {
    const queryClient = useQueryClient()

    return useMutation({
        mutationFn: (request: UpdateCourseRequest) => coursesApi.updateCourse(courseId, request),
        onSuccess: () => refreshCourses(queryClient),
        onError: error => refetchAfterFailure(queryClient, courseId, error),
    })
}

export type CourseStatusCommand = 'publish' | 'unpublish' | 'archive' | 'restore'

const statusCalls = {
    publish: coursesApi.publishCourse,
    unpublish: coursesApi.unpublishCourse,
    archive: coursesApi.archiveCourse,
    restore: coursesApi.restoreCourse,
} satisfies Record<CourseStatusCommand, (id: string) => Promise<unknown>>

/** Publish, unpublish, archive or (Admin) restore (007 US2). */
export function useChangeCourseStatus(courseId: string) {
    const queryClient = useQueryClient()

    return useMutation({
        mutationFn: (command: CourseStatusCommand) => statusCalls[command](courseId),
        onSuccess: () => refreshCourses(queryClient),
        onError: error => refetchAfterFailure(queryClient, courseId, error),
    })
}

/** Admin only: moves the course to another teacher (027 US1). Also refreshes its teacher-change history. */
export function useReassignCourseTeacher(courseId: string) {
    const queryClient = useQueryClient()

    return useMutation({
        mutationFn: (teacherId: string) => coursesApi.reassignCourseTeacher(courseId, teacherId),
        onSuccess: () => refreshCourses(queryClient),
        onError: error => refetchAfterFailure(queryClient, courseId, error),
    })
}

/** Deletes a Draft with no content (007 US3, 001 FR-014a). */
export function useDeleteCourse() {
    const queryClient = useQueryClient()

    return useMutation({
        mutationFn: (courseId: string) => coursesApi.deleteCourse(courseId),
        onSuccess: (_, courseId) => {
            queryClient.removeQueries({ queryKey: coursesQueryKeys.detail(courseId) })
            return refreshCourses(queryClient)
        },
        onError: (error, courseId) => refetchAfterFailure(queryClient, courseId, error),
    })
}
