import { ApiError } from '../../lib/api-client'
import type { UploadError } from './types'

/** research R4: the server checks the same list and the file's content. */
export const ALLOWED_EXTENSIONS = ['pdf', 'doc', 'docx', 'xls', 'xlsx', 'ppt', 'pptx', 'png', 'jpg', 'jpeg', 'gif', 'webp'] as const

export const MAX_FILE_BYTES = 25 * 1024 * 1024

/** The `accept` attribute of the file input. */
export const ACCEPT = ALLOWED_EXTENSIONS.map(extension => `.${extension}`).join(',')

export function fileExtension(fileName: string): string | null {
    const dot = fileName.lastIndexOf('.')

    return dot < 0 || dot === fileName.length - 1 ? null : fileName.slice(dot + 1).toLowerCase()
}

/** The client check before sending (contract, Materials staff item 3). Null means the file can be sent. */
export function checkFile(file: Pick<File, 'name' | 'size'>): UploadError | null {
    const extension = fileExtension(file.name)

    if (!extension || !(ALLOWED_EXTENSIONS as readonly string[]).includes(extension)) {
        return { key: 'type' }
    }

    if (file.size > MAX_FILE_BYTES) {
        return { key: 'tooLarge' }
    }

    if (file.size === 0) {
        return { key: 'content' }
    }

    return null
}

/** Maps a failed upload to its message (contract, Materials staff item 4). */
export function uploadErrorFrom(error: unknown): UploadError {
    if (!(error instanceof ApiError)) {
        return { key: 'network' }
    }

    if (error.status === 413) {
        return { key: 'tooLarge' }
    }

    const body = error.responseBody as { error?: string, remainingBytes?: number } | undefined

    switch (body?.error) {
        case 'TooLarge':
            return { key: 'tooLarge' }
        case 'ExtensionNotAllowed':
            return { key: 'type' }
        case 'ContentMismatch':
        case 'EmptyFile':
            return { key: 'content' }
        case 'QuotaExceeded':
            return { key: 'quota', remainingBytes: body.remainingBytes ?? 0 }
        case 'CourseArchived':
            return { key: 'archived' }
        default:
            return { key: 'generic' }
    }
}

/** True when the upload was cancelled by the user. */
export function isAbort(error: unknown): boolean {
    return error instanceof DOMException && error.name === 'AbortError'
}
