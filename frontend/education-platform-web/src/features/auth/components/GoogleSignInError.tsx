import { useEffect, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'

/** The closed set of `?google=` codes (023 contracts/google-sign-in-api.md) and their messages. */
const MESSAGE_KEYS: Record<string, string> = {
    cancelled: 'auth.google.errors.cancelled',
    unverified: 'auth.google.errors.unverified',
    deactivated: 'auth.google.errors.deactivated',
    conflict: 'auth.google.errors.conflict',
    unavailable: 'auth.google.errors.unavailable',
    'rate-limited': 'auth.google.errors.rateLimited',
}

/**
 * Shows why a Google sign-in did not finish (023 FR-009), then removes `google` from the address so a
 * reload does not show it again. Unknown codes are ignored.
 */
export function GoogleSignInError() {
    const { t } = useTranslation()
    const [searchParams, setSearchParams] = useSearchParams()
    const [code] = useState(() => searchParams.get('google'))

    const hasCode = searchParams.has('google')

    useEffect(() => {
        if (!hasCode) {
            return
        }

        setSearchParams((current) => {
            const next = new URLSearchParams(current)
            next.delete('google')
            return next
        }, { replace: true })
    }, [hasCode, setSearchParams])

    const messageKey = code ? MESSAGE_KEYS[code] : undefined

    if (!messageKey) {
        return null
    }

    return (
        <div role="alert" className="mb-6 rounded-lg bg-red-50 px-3 py-2.5 text-sm text-red-700">
            {t(messageKey)}
        </div>
    )
}
