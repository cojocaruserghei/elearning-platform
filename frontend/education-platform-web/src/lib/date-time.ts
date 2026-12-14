/**
 * Time helpers shared by the catalog (006) and course management (007, research R7). The browser's
 * time zone applies to everything here: users type and read local time, and the API stores UTC.
 */

/**
 * Formats an ISO time in the browser's time zone, with the zone shown. The fields are spelled out:
 * `Intl` refuses `timeZoneName` together with `dateStyle` or `timeStyle` (it throws a RangeError or
 * TypeError).
 */
export function formatSessionTime(iso: string, language: string): string {
    return new Intl.DateTimeFormat(language, {
        year: 'numeric',
        month: 'short',
        day: 'numeric',
        hour: 'numeric',
        minute: '2-digit',
        timeZoneName: 'short',
    }).format(new Date(iso))
}

/** Formats only the time of day, for the end of a session. */
export function formatTimeOfDay(iso: string, language: string): string {
    return new Intl.DateTimeFormat(language, {
        timeStyle: 'short',
    }).format(new Date(iso))
}

/** Formats a date with the time of day, for messages. */
export function formatDateTime(iso: string, language: string): string {
    return new Intl.DateTimeFormat(language, { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(iso))
}

/** Formats a date without the time, for enrollment dates. */
export function formatDate(iso: string, language: string): string {
    return new Intl.DateTimeFormat(language, { dateStyle: 'medium' }).format(new Date(iso))
}

/**
 * Turns a `datetime-local` value ("2026-12-06T10:00"), read in the browser's time zone, into a UTC ISO
 * string. Returns an empty string when the value isn't a valid date.
 */
export function toUtcIso(localValue: string): string {
    if (!localValue) {
        return ''
    }

    const date = new Date(localValue)

    return Number.isNaN(date.getTime()) ? '' : date.toISOString()
}

/** Turns an ISO time into a `datetime-local` value in the browser's time zone. */
export function toLocalInputValue(iso: string): string {
    const date = new Date(iso)

    if (Number.isNaN(date.getTime())) {
        return ''
    }

    const pad = (value: number) => String(value).padStart(2, '0')

    return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}` +
        `T${pad(date.getHours())}:${pad(date.getMinutes())}`
}
