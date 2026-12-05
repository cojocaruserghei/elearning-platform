const FALLBACK = '/'
const MAX_LENGTH = 2048

/**
 * Returns `value` only when it is a path inside this app (006 FR-009); otherwise `/`.
 *
 * Accepted: `/catalog/abc`, `/courses?page=2#top`.
 * Rejected, each giving `/`:
 * - `https://evil.example`, `javascript:alert(1)` (a scheme)
 * - `//evil.example`, `/\evil.example`, `\evil.example` (protocol-relative, or a backslash that
 *   browsers treat as a slash)
 * - `/%2F%2Fevil.example`, `/%5Cevil.example` (encoded slashes or backslashes)
 * - anything with control characters or longer than 2048 characters
 */
export function safeReturnTo(value: string | null | undefined): string {
    if (!value || value.length > MAX_LENGTH) {
        return FALLBACK
    }

    let decoded: string

    try {
        decoded = decodeURIComponent(value)
    } catch {
        return FALLBACK
    }

    for (const candidate of [value, decoded]) {
        if (!candidate.startsWith('/') ||
            candidate.startsWith('//') ||
            candidate.includes('\\') ||
            hasControlCharacter(candidate)) {
            return FALLBACK
        }
    }

    // A last check through the URL parser: the result must stay on this origin.
    const resolved = new URL(value, window.location.origin)

    if (resolved.origin !== window.location.origin) {
        return FALLBACK
    }

    return `${resolved.pathname}${resolved.search}${resolved.hash}`
}

/** Builds `/login?returnTo=...` or `/register?returnTo=...` for the given in-app path. */
export function withReturnTo(page: '/login' | '/register', returnTo: string | null | undefined): string {
    const safe = safeReturnTo(returnTo)

    return safe === FALLBACK
        ? page
        : `${page}?returnTo=${encodeURIComponent(safe)}`
}

function hasControlCharacter(text: string): boolean {
    for (let index = 0; index < text.length; index++) {
        const code = text.charCodeAt(index)

        if (code < 0x20 || code === 0x7f) {
            return true
        }
    }

    return false
}
