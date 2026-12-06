import type { MySession, ScheduleView } from './types'

/**
 * Pure date math for the schedule (spec 010 research R4–R6). Every day is built with
 * `new Date(y, m, d)` in the browser's time zone, and nothing adds 24 hours in milliseconds, so 23- and
 * 25-hour days around DST come out right.
 */

export const MINUTES_PER_DAY = 24 * 60

/** The shortest block the week view draws, so its text stays readable (research R6). */
export const MIN_BLOCK_MINUTES = 30

/** Month view: 6 weeks, so the grid never changes height (research R4). */
export const MONTH_GRID_DAYS = 42

export interface VisibleRange {
    /** Local midnights: 42 for month, 7 for week, 1 for narrow week. */
    days: Date[]
    /** ISO UTC of local midnight one day before `days[0]`. */
    requestFrom: string
    /** ISO UTC of local midnight after the last day. */
    requestTo: string
}

export interface DaySegment {
    session: MySession
    /** Local midnight of the column. */
    day: Date
    /** Wall-clock minutes from that day's midnight, 0–1440. */
    startMinute: number
    endMinute: number
    /** The session started on an earlier day. */
    continuesBefore: boolean
    /** The session ends on a later day. */
    continuesAfter: boolean
    column: number
    columns: number
}

export interface ScheduleParams {
    view: ScheduleView
    anchor: Date
}

export function startOfDay(date: Date): Date {
    return new Date(date.getFullYear(), date.getMonth(), date.getDate())
}

export function addDays(date: Date, days: number): Date {
    return new Date(date.getFullYear(), date.getMonth(), date.getDate() + days)
}

export function isSameDay(a: Date, b: Date): boolean {
    return a.getFullYear() === b.getFullYear() && a.getMonth() === b.getMonth() && a.getDate() === b.getDate()
}

/** `YYYY-MM-DD` of a local date: the URL's `date` value and the key for grouping sessions by day. */
export function toDateKey(date: Date): string {
    const month = String(date.getMonth() + 1).padStart(2, '0')
    const day = String(date.getDate()).padStart(2, '0')

    return `${date.getFullYear()}-${month}-${day}`
}

interface WeekInfo {
    firstDay: number
}

type LocaleWithWeekInfo = Intl.Locale & {
    getWeekInfo?: () => WeekInfo
    weekInfo?: WeekInfo
}

/**
 * The first day of the week for a language, as `Date.getDay()` numbers it (0 = Sunday). It comes from
 * `Intl.Locale` week info, which numbers Monday 1 to Sunday 7; Monday when the browser has none.
 */
export function weekStartDay(language: string): number {
    try {
        const locale = new Intl.Locale(language) as LocaleWithWeekInfo
        const info = locale.getWeekInfo?.() ?? locale.weekInfo
        const firstDay = info?.firstDay

        if (typeof firstDay === 'number' && firstDay >= 1 && firstDay <= 7) {
            return firstDay % 7
        }
    } catch {
        // An unknown language tag: use the fallback.
    }

    return 1
}

export function startOfWeek(date: Date, language: string): Date {
    const offset = (date.getDay() - weekStartDay(language) + 7) % 7

    return addDays(date, -offset)
}

/** The days on screen and the range to ask the API for (research R4). */
export function visibleRange(view: ScheduleView, anchor: Date, narrow: boolean, language: string): VisibleRange {
    let first: Date
    let count: number

    if (view === 'month') {
        first = startOfWeek(new Date(anchor.getFullYear(), anchor.getMonth(), 1), language)
        count = MONTH_GRID_DAYS
    } else if (narrow) {
        first = startOfDay(anchor)
        count = 1
    } else {
        first = startOfWeek(anchor, language)
        count = 7
    }

    const days = Array.from({ length: count }, (_, index) => addDays(first, index))

    return {
        days,
        requestFrom: addDays(first, -1).toISOString(),
        requestTo: addDays(first, count).toISOString(),
    }
}

/** Moves the anchor one step: a month, a week, or a day on a narrow week view. */
export function shiftAnchor(view: ScheduleView, anchor: Date, narrow: boolean, direction: 1 | -1): Date {
    if (view === 'month') {
        const year = anchor.getFullYear()
        const month = anchor.getMonth() + direction
        const lastDay = new Date(year, month + 1, 0).getDate()

        return new Date(year, month, Math.min(anchor.getDate(), lastDay))
    }

    return addDays(anchor, narrow ? direction : 7 * direction)
}

/** The data-model display rule: Live, or Scheduled and not over yet (research R1). */
export function isShown(session: MySession, now: number): boolean {
    if (session.status === 'Live') {
        return true
    }

    return session.status === 'Scheduled' && Date.parse(session.endsAt) > now
}

/** Month view: sessions on their local start day only, in start order. */
export function sessionsByStartDay(sessions: MySession[]): Map<string, MySession[]> {
    const byDay = new Map<string, MySession[]>()
    const sorted = [...sessions].sort((a, b) => Date.parse(a.startsAt) - Date.parse(b.startsAt))

    for (const session of sorted) {
        const key = toDateKey(new Date(session.startsAt))
        const list = byDay.get(key)

        if (list) {
            list.push(session)
        } else {
            byDay.set(key, [session])
        }
    }

    return byDay
}

function wallClockMinutes(date: Date): number {
    return date.getHours() * 60 + date.getMinutes()
}

/**
 * Week view: one block per local day the session touches among `days`, placed by wall-clock minutes from
 * that day's midnight (research R5). Overlap columns are filled in by {@link layoutOverlaps}.
 */
export function daySegments(session: MySession, days: Date[]): DaySegment[] {
    const start = new Date(session.startsAt)
    const end = new Date(session.endsAt)
    const segments: DaySegment[] = []

    for (const day of days) {
        const dayStart = startOfDay(day)
        const dayEnd = addDays(dayStart, 1)

        if (start >= dayEnd || end <= dayStart) {
            continue
        }

        const continuesBefore = start < dayStart
        const continuesAfter = end > dayEnd
        const startMinute = continuesBefore ? 0 : wallClockMinutes(start)
        const endMinute = end >= dayEnd ? MINUTES_PER_DAY : wallClockMinutes(end)

        segments.push({
            session,
            day: dayStart,
            startMinute,
            // The repeated hour when clocks go back can put the end before the start.
            endMinute: Math.max(endMinute, startMinute),
            continuesBefore,
            continuesAfter,
            column: 0,
            columns: 1,
        })
    }

    return segments
}

/** The minutes a block covers on screen: at least {@link MIN_BLOCK_MINUTES}, inside the day. */
export function drawnSpan(segment: Pick<DaySegment, 'startMinute' | 'endMinute'>): { top: number; bottom: number } {
    const top = Math.min(segment.startMinute, MINUTES_PER_DAY - MIN_BLOCK_MINUTES)
    const bottom = Math.min(MINUTES_PER_DAY, Math.max(segment.endMinute, top + MIN_BLOCK_MINUTES))

    return { top, bottom }
}

/**
 * Places one day's overlapping blocks side by side (research R6). Each group of blocks that overlap on
 * screen gets as many columns as it needs, and every block in the group shares that count.
 */
export function layoutOverlaps(segments: DaySegment[]): DaySegment[] {
    const sorted = [...segments].sort((a, b) => {
        const spanA = drawnSpan(a)
        const spanB = drawnSpan(b)

        return spanA.top - spanB.top || spanB.bottom - spanA.bottom
    })

    const result: DaySegment[] = []
    let group: DaySegment[] = []
    let columnEnds: number[] = []
    let groupBottom = -1

    const closeGroup = () => {
        for (const segment of group) {
            result.push({ ...segment, columns: columnEnds.length })
        }

        group = []
        columnEnds = []
        groupBottom = -1
    }

    for (const segment of sorted) {
        const { top, bottom } = drawnSpan(segment)

        if (group.length > 0 && top >= groupBottom) {
            closeGroup()
        }

        let column = columnEnds.findIndex(columnEnd => columnEnd <= top)

        if (column === -1) {
            column = columnEnds.length
            columnEnds.push(bottom)
        } else {
            columnEnds[column] = bottom
        }

        group.push({ ...segment, column })
        groupBottom = Math.max(groupBottom, bottom)
    }

    closeGroup()

    return result
}

/** Every block of the visible week, laid out per day. */
export function weekSegments(sessions: MySession[], days: Date[]): DaySegment[] {
    return days.flatMap(day =>
        layoutOverlaps(sessions.flatMap(session => daySegments(session, [day]))),
    )
}

const DATE_PARAM = /^(\d{4})-(\d{2})-(\d{2})$/

/**
 * Reads `view` and `date` from the URL. A bad or missing value falls back to month view (week view on a
 * narrow screen) and today (contracts/schedule-page.md, Route).
 */
export function parseScheduleParams(params: URLSearchParams, narrow: boolean, today: Date): ScheduleParams {
    const viewParam = params.get('view')
    const view: ScheduleView = viewParam === 'month' || viewParam === 'week' ? viewParam : narrow ? 'week' : 'month'

    return { view, anchor: parseDateParam(params.get('date')) ?? startOfDay(today) }
}

function parseDateParam(value: string | null): Date | null {
    const match = value ? DATE_PARAM.exec(value) : null

    if (!match) {
        return null
    }

    const year = Number(match[1])
    const month = Number(match[2]) - 1
    const day = Number(match[3])
    const date = new Date(year, month, day)

    // Rejects values such as 2026-02-31, which Date would roll over.
    return date.getFullYear() === year && date.getMonth() === month && date.getDate() === day ? date : null
}
