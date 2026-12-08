import { useEffect, useRef } from 'react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'

import { refreshAccessToken } from '../lib/api-client'
import { queryClient } from '../lib/query-client'
import { safeReturnTo } from '../lib/return-to'

/**
 * 023 research R3 step 4: the API has just set the refresh cookie. Get the access token from it, as any
 * refresh does, then continue to where the user was going. Runs once, even when React runs effects twice.
 */
export function GoogleSignInCompletePage() {
    const { t } = useTranslation()
    const navigate = useNavigate()
    const [searchParams] = useSearchParams()
    const started = useRef(false)

    useEffect(() => {
        if (started.current) {
            return
        }

        started.current = true
        const returnTo = safeReturnTo(searchParams.get('returnTo'))

        void (async () => {
            const accessToken = await refreshAccessToken()

            if (accessToken) {
                // As after a password sign-in: nothing cached from before belongs to this user.
                queryClient.removeQueries()
                navigate(returnTo, { replace: true })
            } else {
                navigate('/login?google=cancelled', { replace: true })
            }
        })()
    }, [navigate, searchParams])

    return (
        <div className="flex min-h-screen flex-col items-center justify-center gap-4 bg-slate-50 px-4">
            <span
                aria-hidden="true"
                className="h-8 w-8 animate-spin rounded-full border-4 border-indigo-200 border-t-indigo-600"
            />
            <p role="status" aria-live="polite" className="text-sm text-slate-600">
                {t('auth.google.completing')}
            </p>
        </div>
    )
}
