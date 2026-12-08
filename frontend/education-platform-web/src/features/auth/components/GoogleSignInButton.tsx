import { useEffect, useState, type MouseEvent } from 'react'
import { useTranslation } from 'react-i18next'

import { googleSignInStartUrl, isGoogleSignInHost, type GoogleSignInFrom } from '../google-host'
import { useExternalProviders } from '../hooks/use-external-providers'

interface GoogleSignInButtonProps {
    from: GoogleSignInFrom
    /** Already passed through `safeReturnTo`. */
    returnTo: string
}

/**
 * "Continue with Google" and the "or" divider under it (023 contracts/ui.md). Shown only when Google is
 * configured and the page is on a host Google accepts. A plain link, because the sign-in is a page
 * navigation; after a press it shows the working state until the page is left or comes back from the
 * browser's history.
 */
export function GoogleSignInButton({ from, returnTo }: GoogleSignInButtonProps) {
    const { t, i18n } = useTranslation()
    const providers = useExternalProviders()
    const [working, setWorking] = useState(false)

    useEffect(() => {
        // Back from Google restores this page from the cache with the working state still on.
        function reset() {
            setWorking(false)
        }

        window.addEventListener('pageshow', reset)

        return () => window.removeEventListener('pageshow', reset)
    }, [])

    if (!isGoogleSignInHost(window.location.hostname) || !providers.data?.providers.includes('Google')) {
        return null
    }

    function handleClick(event: MouseEvent<HTMLAnchorElement>) {
        if (working) {
            event.preventDefault()
            return
        }

        setWorking(true)
    }

    return (
        <div className="mb-6">
            <a
                href={googleSignInStartUrl(from, returnTo, i18n.language)}
                onClick={handleClick}
                aria-busy={working}
                aria-disabled={working}
                className={`flex min-h-11 w-full items-center justify-center gap-3 rounded-lg border border-slate-300 bg-white px-4 py-2.5 text-sm font-medium text-slate-800 transition hover:bg-slate-50 focus:outline-none focus-visible:ring-2 focus-visible:ring-indigo-500 focus-visible:ring-offset-2 ${working ? 'cursor-wait opacity-70' : ''}`}
            >
                {working ? (
                    <span
                        aria-hidden="true"
                        className="h-[18px] w-[18px] animate-spin rounded-full border-2 border-slate-300 border-t-slate-600"
                    />
                ) : (
                    <GoogleLogo />
                )}
                <span>{working ? t('auth.google.connecting') : t('auth.google.continue')}</span>
            </a>

            <div className="mt-6 flex items-center gap-3 text-xs uppercase tracking-wide text-slate-500">
                <span aria-hidden="true" className="h-px flex-1 bg-slate-200" />
                <span>{t('auth.google.or')}</span>
                <span aria-hidden="true" className="h-px flex-1 bg-slate-200" />
            </div>
        </div>
    )
}

/** Google's multicolour "G", as its branding rules ask for. */
function GoogleLogo() {
    return (
        <svg aria-hidden="true" width="18" height="18" viewBox="0 0 48 48">
            <path fill="#EA4335" d="M24 9.5c3.54 0 6.71 1.22 9.21 3.6l6.85-6.85C35.9 2.38 30.47 0 24 0 14.62 0 6.51 5.38 2.56 13.22l7.98 6.19C12.43 13.72 17.74 9.5 24 9.5z" />
            <path fill="#4285F4" d="M46.98 24.55c0-1.57-.15-3.09-.38-4.55H24v9.02h12.94c-.58 2.96-2.26 5.48-4.78 7.18l7.73 6c4.51-4.18 7.09-10.36 7.09-17.65z" />
            <path fill="#FBBC05" d="M10.53 28.59c-.48-1.45-.76-2.99-.76-4.59s.27-3.14.76-4.59l-7.98-6.19C.92 16.46 0 20.12 0 24c0 3.88.92 7.54 2.56 10.78l7.97-6.19z" />
            <path fill="#34A853" d="M24 48c6.48 0 11.93-2.13 15.89-5.81l-7.73-6c-2.15 1.45-4.92 2.3-8.16 2.3-6.26 0-11.57-4.22-13.47-9.91l-7.98 6.19C6.51 42.62 14.62 48 24 48z" />
        </svg>
    )
}
