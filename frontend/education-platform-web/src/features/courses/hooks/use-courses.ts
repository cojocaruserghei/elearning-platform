
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { useRef } from 'react'

import { coursesApi } from '../api/courses-api'
import type { Course, GetCoursesParams } from '../types'

export const coursesQueryKeys = {
    all: ['courses'] as const,

    lists: () => [...coursesQueryKeys.all, 'list'] as const,

    list: (params: GetCoursesParams) =>
        [...coursesQueryKeys.lists(), params] as const,

    details: () => [...coursesQueryKeys.all, 'detail'] as const,

    detail: (id: string) =>
        [...coursesQueryKeys.details(), id] as const,

    // 027: under the course's detail key, so a course change refreshes them too.
    teacherChanges: (id: string) =>
        [...coursesQueryKeys.detail(id), 'teacher-changes'] as const,

    teacherClashes: (id: string, teacherId: string) =>
        [...coursesQueryKeys.detail(id), 'teacher-clashes', teacherId] as const,
}

/** One page of the Courses list. Keeps the last page on screen while the next one loads (020 research R8). */
export function useCourses(params: GetCoursesParams = {}) {
    return useQuery({
        queryKey: coursesQueryKeys.list(params),
        queryFn: () => coursesApi.getCourses(params),
        placeholderData: keepPreviousData,
    })
}

/** Poll every 3 s while a new cover is checked, for at most 2 minutes (019 contracts/ui.md). */
export const COVER_POLL_INTERVAL_MS = 3000
export const COVER_POLL_LIMIT_MS = 2 * 60 * 1000

/** The refetch interval for a course first seen Scanning at `scanningSince`. */
export function coverPollInterval(
    course: Course | undefined,
    scanningSince: number,
    now: number = Date.now(),
): number | false {
    if (course?.coverUploadStatus !== 'Scanning') {
        return false
    }

    return now - scanningSince < COVER_POLL_LIMIT_MS ? COVER_POLL_INTERVAL_MS : false
}

/** One course. Polls while its new cover is `Scanning`. */
export function useCourse(id: string) {
    const scanningSince = useRef<number | null>(null)

    return useQuery({
        queryKey: coursesQueryKeys.detail(id),
        queryFn: () => coursesApi.getCourseById(id),
        enabled: Boolean(id),
        refetchInterval: query => {
            const course = query.state.data

            if (course?.coverUploadStatus !== 'Scanning') {
                scanningSince.current = null
                return false
            }

            scanningSince.current ??= Date.now()
            return coverPollInterval(course, scanningSince.current)
        },
    })
}
