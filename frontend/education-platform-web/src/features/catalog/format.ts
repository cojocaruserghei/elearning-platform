/**
 * Formats an ISO time in the browser's time zone, with the zone shown (006 Frontend Experience).
 */
export function formatSessionTime(iso: string, language: string): string {
    return new Intl.DateTimeFormat(language, {
        dateStyle: 'medium',
        timeStyle: 'short',
        timeZoneName: 'short',
    }).format(new Date(iso))
}

/** Formats only the time of day, for the end of a session. */
export function formatTimeOfDay(iso: string, language: string): string {
    return new Intl.DateTimeFormat(language, {
        timeStyle: 'short',
    }).format(new Date(iso))
}
