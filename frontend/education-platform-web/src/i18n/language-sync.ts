import { useEffect, useRef } from 'react'
import { useTranslation } from 'react-i18next'

import { useCurrentUser } from '../features/auth/hooks/use-current-user'

export const SUPPORTED_LANGUAGES = ['en', 'ro', 'ru'] as const
export const LANGUAGE_STORAGE_KEY = 'education-platform-language'

type Supported = (typeof SUPPORTED_LANGUAGES)[number]

function supported(language: string | null | undefined): Supported | null {
    const code = language?.slice(0, 2).toLowerCase()
    return SUPPORTED_LANGUAGES.find(candidate => candidate === code) ?? null
}

/** The first supported browser language, or null. */
export function browserLanguage(languages: readonly string[] = navigator.languages ?? [navigator.language]): Supported | null {
    for (const language of languages) {
        const match = supported(language)
        if (match) {
            return match
        }
    }

    return null
}

/**
 * The UI language (014 research R8): the account's preferred language, else the saved choice, else the
 * browser language, else English.
 */
export function pickLanguage(
    preferred: string | null | undefined,
    saved: string | null | undefined,
    browser: readonly string[] = [],
): Supported {
    return supported(preferred) ?? supported(saved) ?? browserLanguage(browser) ?? 'en'
}

/**
 * Applies the signed-in user's preferred language once per sign-in. After that the user's own choices
 * win until they sign in again.
 */
export function useLanguageSync(): void {
    const { i18n } = useTranslation()
    const { data: currentUser } = useCurrentUser()
    const appliedFor = useRef<string | null>(null)

    useEffect(() => {
        if (!currentUser || appliedFor.current === currentUser.id) {
            return
        }

        appliedFor.current = currentUser.id
        const preferred = supported(currentUser.preferredLanguage)
        if (preferred && preferred !== i18n.language) {
            void i18n.changeLanguage(preferred)
        }
    }, [currentUser, i18n])
}
