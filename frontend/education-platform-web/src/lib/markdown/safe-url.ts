const allowedProtocols = ['http:', 'https:', 'mailto:']

const emailAddress = /^[^\s@/:]+@[^\s@/:]+\.[^\s@/:]+$/

/**
 * Keeps only http, https and mailto links, and relative ones. Anything else (javascript:, data:, ...)
 * becomes an empty URL (007 SC-003, 026 research R6).
 */
export function safeUrl(url: string): string {
    try {
        const parsed = new URL(url, window.location.origin)

        return allowedProtocols.includes(parsed.protocol) ? url : ''
    } catch {
        return ''
    }
}

/**
 * Turns what a user typed in the link dialog into a link address, or null when it can't be one: only
 * absolute http, https and mailto addresses. `www.` gets `https://`, and a bare email address gets
 * `mailto:` (026 research R6).
 */
export function normalizeLinkInput(input: string): string | null {
    const trimmed = input.trim()

    if (!trimmed) {
        return null
    }

    let candidate = trimmed

    if (/^www\./i.test(trimmed)) {
        candidate = `https://${trimmed}`
    } else if (emailAddress.test(trimmed)) {
        candidate = `mailto:${trimmed}`
    }

    try {
        const parsed = new URL(candidate)

        if (!allowedProtocols.includes(parsed.protocol)) {
            return null
        }

        if (parsed.protocol !== 'mailto:' && !parsed.hostname) {
            return null
        }

        return candidate
    } catch {
        return null
    }
}
