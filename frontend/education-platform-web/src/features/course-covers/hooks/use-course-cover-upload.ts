import { useMutation, useQueryClient } from '@tanstack/react-query'

import { catalogQueryKeys } from '../../catalog/hooks/use-catalog-courses'
import { coursesQueryKeys } from '../../courses/hooks/use-courses'
import type { Course } from '../../courses/types'
import { courseCoversApi } from '../api/course-covers-api'
import type { CoverCropArea } from '../types'

export interface CoverUploadInput {
    file: File
    crop: CoverCropArea
    onProgress?: (loaded: number, total: number) => void
}

function useRefreshCovers() {
    const queryClient = useQueryClient()

    // Every list and details screen shows covers (019 FR-009).
    return () => Promise.all([
        queryClient.invalidateQueries({ queryKey: coursesQueryKeys.all }),
        queryClient.invalidateQueries({ queryKey: catalogQueryKeys.all }),
    ])
}

/** PUT /api/courses/{id}/cover. The course turns Scanning at once and is polled until the check ends. */
export function useUploadCourseCover(courseId: string) {
    const queryClient = useQueryClient()
    const refresh = useRefreshCovers()

    return useMutation({
        mutationFn: ({ file, crop, onProgress }: CoverUploadInput) =>
            courseCoversApi.upload(courseId, file, crop, onProgress),
        onSuccess: ({ coverUploadStatus }) => {
            queryClient.setQueryData<Course>(coursesQueryKeys.detail(courseId), current =>
                current ? { ...current, coverUploadStatus } : current)
            return refresh()
        },
    })
}

/** DELETE /api/courses/{id}/cover. */
export function useRemoveCourseCover(courseId: string) {
    const refresh = useRefreshCovers()

    return useMutation({
        mutationFn: () => courseCoversApi.remove(courseId),
        onSuccess: refresh,
    })
}
