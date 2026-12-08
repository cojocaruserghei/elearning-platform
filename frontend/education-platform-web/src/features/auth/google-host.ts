import { apiBaseUrl } from '../../lib/api-client'

const IPV4 = /^\d{1,3}(\.\d{1,3}){3}$/

/**
 * Whether Google accepts sign-in on this host (023 FR-001, research R10): `localhost` and domain names do,
 * a bare IP address does not, so the local-network `https://<LAN_IP>:8443` hides the button.
 */
export function isGoogleSignInHost(hostname: string): boolean {
    const host = hostname.trim().toLowerCase()

    if (!host) {
        return false
    }

    // An IPv6 literal: `[::1]` in a URL, `::1` bare.
    if (host.startsWith('[') || host.includes(':')) {
        return false
    }

    return !IPV4.test(host)
}

export type GoogleSignInFrom = 'login' | 'register'

const LANGUAGES = ['en', 'ro', 'ru']

/** The API step that sends the browser to Google (023 contracts/google-sign-in-api.md). */
export function googleSignInStartUrl(from: GoogleSignInFrom, returnTo: string, language: string): string {
    const params = new URLSearchParams({ from, returnTo })
    const primary = language.split('-')[0].toLowerCase()

    if (LANGUAGES.includes(primary)) {
        params.set('language', primary)
    }

    return `${apiBaseUrl}/api/identity/google/start?${params.toString()}`
}
