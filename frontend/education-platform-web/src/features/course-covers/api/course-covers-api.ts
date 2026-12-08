import { apiBaseUrl, apiClient } from '../../../lib/api-client'
import type { CoverCropArea, UploadCourseCoverResponse } from '../types'

/** 019 contracts/course-cover-api.md. */
export const courseCoversApi = {
    upload(
        courseId: string,
        file: File,
        crop: CoverCropArea,
        onProgress?: (loaded: number, total: number) => void,
    ): Promise<UploadCourseCoverResponse> {
        const formData = new FormData()
        formData.append('file', file)
        formData.append('cropX', String(crop.x))
        formData.append('cropY', String(crop.y))
        formData.append('cropWidth', String(crop.width))
        formData.append('cropHeight', String(crop.height))

        return apiClient.upload<UploadCourseCoverResponse>(
            `/api/courses/${encodeURIComponent(courseId)}/cover`,
            formData,
            { method: 'PUT', onProgress },
        )
    },

    remove(courseId: string): Promise<void> {
        return apiClient.delete<void>(`/api/courses/${encodeURIComponent(courseId)}/cover`)
    },
}

/**
 * Published covers come as a path on the API (`/api/public/course-covers/…`); signed links are absolute.
 * Paths get the API base URL, which is empty when the API shares the page's origin.
 */
export function resolveCoverUrl(url: string | null | undefined): string | null {
    if (!url) {
        return null
    }

    return url.startsWith('/') ? `${apiBaseUrl}${url}` : url
}
