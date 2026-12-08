// Mirrors specs/019-course-cover-image/contracts/course-cover-api.md.

/** The latest cover upload's state; null when there is none. Only owners and Admins get it. */
export type CoverUploadStatus = 'Scanning' | 'Rejected'

/** The 16:9 area to cut, in pixels of the upright picture. */
export interface CoverCropArea {
    x: number
    y: number
    width: number
    height: number
}

export interface UploadCourseCoverResponse {
    coverUploadStatus: CoverUploadStatus
}

export type CoverSize = 'card' | 'banner'
