import type { CoverCropArea } from './types'

/** Client-side copies of the 019 server rules (data-model.md "CourseCoverRules"). The server checks again. */
export const MAX_COVER_BYTES = 5 * 1024 * 1024
export const MIN_COVER_WIDTH = 640
export const MIN_COVER_HEIGHT = 360
export const COVER_ASPECT = 16 / 9
export const COVER_TYPES = ['image/jpeg', 'image/png', 'image/webp']
export const COVER_EXTENSIONS = ['.jpg', '.jpeg', '.png', '.webp']

export type CoverFileProblem = 'wrongType' | 'tooLarge' | 'tooSmall'

/** The type and size checks that need no decoding. */
export function checkCoverFile(file: File): CoverFileProblem | null {
    const name = file.name.toLowerCase()
    const typeOk = COVER_TYPES.includes(file.type) || COVER_EXTENSIONS.some(extension => name.endsWith(extension))

    if (!typeOk) {
        return 'wrongType'
    }

    return file.size > MAX_COVER_BYTES ? 'tooLarge' : null
}

export function isBigEnough(size: { width: number, height: number }): boolean {
    return size.width >= MIN_COVER_WIDTH && size.height >= MIN_COVER_HEIGHT
}

/** The picture's upright size, as the browser shows it (EXIF orientation applied). */
export function readImageSize(file: File): Promise<{ width: number, height: number }> {
    return new Promise((resolve, reject) => {
        const url = URL.createObjectURL(file)
        const image = new Image()
        image.onload = () => {
            resolve({ width: image.naturalWidth, height: image.naturalHeight })
            URL.revokeObjectURL(url)
        }
        image.onerror = () => {
            URL.revokeObjectURL(url)
            reject(new Error('The picture could not be read.'))
        }
        image.src = url
    })
}

/**
 * The largest zoom that keeps the area at least 640 × 360 source pixels (019 research R2). At zoom 1 the
 * frame is the largest 16:9 area that fits the picture.
 */
export function maxCoverZoom(size: { width: number, height: number }): number {
    const fullWidth = Math.min(size.width, size.height * COVER_ASPECT)

    return Math.max(1, fullWidth / MIN_COVER_WIDTH)
}

/**
 * Rounds the cropper's area to whole pixels that the server accepts: at least 640 × 360, 16:9, inside the
 * picture. The cropper can be off by a pixel after rounding.
 */
export function normalizeCrop(area: CoverCropArea, size: { width: number, height: number }): CoverCropArea {
    let width = Math.max(MIN_COVER_WIDTH, Math.round(area.width))
    width = Math.min(width, size.width, Math.floor(size.height * COVER_ASPECT))
    const height = Math.max(MIN_COVER_HEIGHT, Math.round(width / COVER_ASPECT))
    const x = Math.min(Math.max(0, Math.round(area.x)), Math.max(0, size.width - width))
    const y = Math.min(Math.max(0, Math.round(area.y)), Math.max(0, size.height - height))

    return { x, y, width, height }
}
