/** Seconds from `m:ss` or `h:mm:ss`, or null. The first part has no limit of 59 (contracts/questions-ui.md). */
export function parseRecordingTime(text: string): number | null {
    const match = /^(\d{1,3}):([0-5]\d)(?::([0-5]\d))?$/.exec(text.trim())
    if (!match) {
        return null
    }

    const [first, second, third] = match.slice(1).map(Number)

    return match[3] === undefined ? first! * 60 + second! : first! * 3600 + second! * 60 + third!
}

/** `?t=` of the recording page: whole seconds, cut to the length; 0 for anything else. */
export function parseStartTime(value: string | null, durationSeconds: number | null): number {
    if (value === null || !/^\d+$/.test(value)) {
        return 0
    }

    return Math.min(Number(value), durationSeconds ?? 0)
}
