import type { Language } from './types'

/** Client-side copies of the 014 server rules (data-model.md, contracts/profiles-ui.md). */
export const MAX_BIO_LENGTH = 500
export const MAX_DISPLAY_NAME_LENGTH = 256
export const LANGUAGES: Language[] = ['en', 'ro', 'ru']

export const MAX_AVATAR_BYTES = 2 * 1024 * 1024
export const AVATAR_EXTENSIONS = ['.jpg', '.jpeg', '.png', '.webp']

/** A client-side check before upload: the server checks again. */
export function checkAvatarFile(file: File): 'tooLarge' | 'type' | null {
    const name = file.name.toLowerCase()

    if (!AVATAR_EXTENSIONS.some(extension => name.endsWith(extension))) {
        return 'type'
    }

    return file.size > MAX_AVATAR_BYTES ? 'tooLarge' : null
}

export const MIN_PASSWORD_LENGTH = 12

/** The 005 FR-002 rules, checked in the browser before sending. */
export function passwordProblem(password: string): 'length' | 'digit' | 'upper' | 'lower' | null {
    if (password.length < MIN_PASSWORD_LENGTH) {
        return 'length'
    }

    if (!/[0-9]/.test(password)) {
        return 'digit'
    }

    if (!/[A-Z]/.test(password)) {
        return 'upper'
    }

    return /[a-z]/.test(password) ? null : 'lower'
}
