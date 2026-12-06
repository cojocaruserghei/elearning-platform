import { useCallback, useState } from 'react'

import { materialsApi } from '../../materials/api/materials-api'
import { uploadErrorFrom } from '../../materials/file-rules'
import type { UploadError } from '../../materials/types'
import { hubErrorMessage, type ClassroomHub } from '../hub/classroom-hub'

export type ShareFailure =
    | { kind: 'upload', error: UploadError }
    | { kind: 'hub', message: string | null }

/**
 * Sharing a document (017 FR-012, FR-012a): upload a new file through the 012 materials endpoint with
 * progress and then share it, or share a Clean course material. The hub checks the rules again.
 */
export function useShareDocument(courseId: string, getHub: () => ClassroomHub | null) {
    const [progress, setProgress] = useState<number | null>(null)
    const [isSharing, setIsSharing] = useState(false)

    const shareExisting = useCallback(async (materialId: string, content: string | null): Promise<ShareFailure | null> => {
        const hub = getHub()

        if (!hub) return { kind: 'hub', message: null }

        try {
            await hub.shareMaterial(materialId, content)
            return null
        } catch (error) {
            return { kind: 'hub', message: hubErrorMessage(error) }
        }
    }, [getHub])

    const share = useCallback(async (
        source: { file: File } | { materialId: string },
        content: string | null,
    ): Promise<ShareFailure | null> => {
        setIsSharing(true)

        try {
            if ('materialId' in source) {
                return await shareExisting(source.materialId, content)
            }

            setProgress(0)
            let materialId: string

            try {
                const material = await materialsApi.uploadMaterial(courseId, source.file, {}, {
                    onProgress: (loaded, total) => setProgress(total > 0 ? loaded / total : 0),
                })
                materialId = material.id
            } catch (error) {
                return { kind: 'upload', error: uploadErrorFrom(error) }
            }

            return await shareExisting(materialId, content)
        } finally {
            setIsSharing(false)
            setProgress(null)
        }
    }, [courseId, shareExisting])

    return { share, progress, isSharing }
}
