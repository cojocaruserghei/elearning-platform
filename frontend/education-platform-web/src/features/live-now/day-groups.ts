import type { LiveNowUpcomingItem } from './types'

/** One day of the upcoming list (018 FR-006, contracts/ui.md). */
export interface DayGroup<T> {
    /** Local date as YYYY-MM-DD. */
    key: string
    /** Local midnight of that day. */
    date: Date
    relative: 'today' | 'tomorrow' | null
    items: T[]
}

function pad(value: number): string {
    return String(value).padStart(2, '0')
}

/** The local calendar date of `date` as YYYY-MM-DD. */
export function localDateKey(date: Date): string {
    return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`
}

function addDays(date: Date, days: number): Date {
    const next = new Date(date.getFullYear(), date.getMonth(), date.getDate())
    next.setDate(next.getDate() + days)
    return next
}

/**
 * Groups items by the local date they start on, in start order, naming today and tomorrow. `now` is the
 * browser's clock (contracts/live-now-api.md: `serverNow` is not used for grouping).
 */
export function groupByDay<T extends { startsAt: string }>(items: readonly T[], now: number): DayGroup<T>[] {
    const today = localDateKey(new Date(now))
    const tomorrow = localDateKey(addDays(new Date(now), 1))
    const groups = new Map<string, DayGroup<T>>()
    const sorted = [...items].sort((a, b) => Date.parse(a.startsAt) - Date.parse(b.startsAt))

    for (const item of sorted) {
        const start = new Date(item.startsAt)
        const key = localDateKey(start)
        let group = groups.get(key)

        if (!group) {
            group = {
                key,
                date: new Date(start.getFullYear(), start.getMonth(), start.getDate()),
                relative: key === today ? 'today' : key === tomorrow ? 'tomorrow' : null,
                items: [],
            }
            groups.set(key, group)
        }

        group.items.push(item)
    }

    return [...groups.values()]
}

/**
 * "14:00–15:30", or "14:00–01:00 (10 Dec)" when the session ends on a later local date (spec Edge Cases).
 */
export function formatHours(startsAt: string, endsAt: string, language: string): string {
    const start = new Date(startsAt)
    const end = new Date(endsAt)
    const time = new Intl.DateTimeFormat(language, { hour: '2-digit', minute: '2-digit' })
    const hours = `${time.format(start)}–${time.format(end)}`

    if (localDateKey(start) === localDateKey(end)) {
        return hours
    }

    const day = new Intl.DateTimeFormat(language, { day: 'numeric', month: 'short' })
    return `${hours} (${day.format(end)})`
}

/** Whole hours and minutes between start and end, never negative. */
export function getDuration(startsAt: string, endsAt: string): { hours: number, minutes: number } {
    const totalMinutes = Math.max(0, Math.round((Date.parse(endsAt) - Date.parse(startsAt)) / 60_000))

    return { hours: Math.floor(totalMinutes / 60), minutes: totalMinutes % 60 }
}

/** "1 h 30 min", "2 h" or "45 min" as translation key and values. */
export function durationLabel(startsAt: string, endsAt: string): { key: string, values: Record<string, number> } {
    const { hours, minutes } = getDuration(startsAt, endsAt)

    if (hours > 0 && minutes > 0) {
        return { key: 'liveNow.upcoming.durationHoursMinutes', values: { hours, minutes } }
    }

    return hours > 0
        ? { key: 'liveNow.upcoming.durationHours', values: { hours } }
        : { key: 'liveNow.upcoming.durationMinutes', values: { minutes } }
}

/** Start shows on sessions the caller teaches once their start window has opened (018 research R3). */
export function canStart(item: Pick<LiveNowUpcomingItem, 'isTeaching' | 'startWindowOpensAt'>, now: number): boolean {
    return item.isTeaching && now >= Date.parse(item.startWindowOpensAt)
}
