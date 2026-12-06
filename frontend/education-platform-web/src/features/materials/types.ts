// Mirrors src/EducationPlatform.Api/Endpoints/Materials/DTO (012 contracts/materials-api.md).

export type ScanStatus = 'Pending' | 'Clean' | 'Infected'

export interface Material {
    id: string
    title: string | null
    description: string | null
    fileName: string
    contentType: string
    sizeBytes: number
    scanStatus: ScanStatus
    uploadedAt: string
}

export interface MaterialUsage {
    usedBytes: number
    quotaBytes: number
}

/** Students get only Clean materials and `usage: null`. */
export interface MaterialsResponse {
    materials: Material[]
    usage: MaterialUsage | null
}

export interface DownloadLink {
    url: string
    expiresAt: string
}

/** The `materials.errors.*` keys of contracts/course-content-ui.md. */
export type UploadErrorKey = 'tooLarge' | 'type' | 'content' | 'quota' | 'archived' | 'network' | 'generic'

export interface UploadError {
    key: UploadErrorKey
    /** For `quota`: the space left in the course, in bytes. */
    remainingBytes?: number
}
