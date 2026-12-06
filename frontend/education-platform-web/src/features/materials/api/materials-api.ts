import { apiClient, type UploadOptions } from '../../../lib/api-client'
import type { DownloadLink, Material, MaterialsResponse } from '../types'

const base = (courseId: string) => `/api/courses/${encodeURIComponent(courseId)}/materials`

export interface MaterialDetails {
    title?: string
    description?: string
}

export const materialsApi = {
    /** Staff get every status and the usage; students get Clean materials only. */
    getMaterials(courseId: string): Promise<MaterialsResponse> {
        return apiClient.get<MaterialsResponse>(base(courseId))
    },

    /** One file per request (contract, POST). The server answers 201 with the Pending material. */
    uploadMaterial(courseId: string, file: File, details: MaterialDetails = {}, options?: UploadOptions): Promise<Material> {
        const form = new FormData()
        form.append('file', file, file.name)

        if (details.title?.trim()) {
            form.append('title', details.title.trim())
        }

        if (details.description?.trim()) {
            form.append('description', details.description.trim())
        }

        return apiClient.upload<Material>(base(courseId), form, options)
    },

    /** A signed URL valid for 5 minutes (research R9). */
    getDownloadLink(courseId: string, materialId: string): Promise<DownloadLink> {
        return apiClient.get<DownloadLink>(`${base(courseId)}/${encodeURIComponent(materialId)}/download`)
    },

    deleteMaterial(courseId: string, materialId: string): Promise<void> {
        return apiClient.delete<void>(`${base(courseId)}/${encodeURIComponent(materialId)}`)
    },
}
