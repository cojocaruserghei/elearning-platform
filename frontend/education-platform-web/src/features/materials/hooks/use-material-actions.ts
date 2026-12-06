import { useMutation, useQueryClient } from '@tanstack/react-query'

import { shouldRefetchCourse } from '../../../lib/problem-messages'
import { coursesQueryKeys } from '../../courses/hooks/use-courses'
import { materialsApi } from '../api/materials-api'
import { materialsQueryKeys } from './use-materials'

/** Opens a signed URL through a hidden link, so the browser downloads with the server's file name. */
export function openDownload(url: string): void {
    const link = document.createElement('a')
    link.href = url
    link.rel = 'noopener'
    link.style.display = 'none'
    document.body.appendChild(link)
    link.click()
    link.remove()
}

/** Download: asks for a 5-minute signed URL, then follows it (contract, Download). */
export function useDownloadMaterial(courseId: string) {
    return useMutation({
        mutationFn: (materialId: string) => materialsApi.getDownloadLink(courseId, materialId),
        onSuccess: link => openDownload(link.url),
    })
}

/** Delete (US3): removes the row; the file is deleted in the background. */
export function useDeleteMaterial(courseId: string) {
    const queryClient = useQueryClient()

    return useMutation({
        mutationFn: (materialId: string) => materialsApi.deleteMaterial(courseId, materialId),
        onSuccess: () => queryClient.invalidateQueries({ queryKey: materialsQueryKeys.list(courseId) }),
        onError: error => {
            void queryClient.invalidateQueries({ queryKey: materialsQueryKeys.list(courseId) })

            if (shouldRefetchCourse(error)) {
                void queryClient.invalidateQueries({ queryKey: coursesQueryKeys.detail(courseId) })
            }
        },
    })
}
