import { useQuery } from '@tanstack/react-query'

import { coursesApi } from '../api/courses-api'
import { coursesQueryKeys } from './use-courses'

/** The clash warning for the selected teacher (027 FR-016). Runs only once a teacher is selected. */
export function useCourseTeacherClashes(courseId: string, teacherId: string | null) {
    return useQuery({
        queryKey: coursesQueryKeys.teacherClashes(courseId, teacherId ?? ''),
        queryFn: () => coursesApi.getCourseTeacherClashes(courseId, teacherId!),
        enabled: Boolean(courseId && teacherId),
        staleTime: 0,
    })
}

/** The course's teacher-change history, newest first (027 FR-015). Admins only. */
export function useCourseTeacherChanges(courseId: string, enabled: boolean) {
    return useQuery({
        queryKey: coursesQueryKeys.teacherChanges(courseId),
        queryFn: () => coursesApi.getCourseTeacherChanges(courseId),
        enabled: Boolean(courseId) && enabled,
    })
}
