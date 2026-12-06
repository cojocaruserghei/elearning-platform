import { describe, expect, it } from 'vitest'

import {
    addDays,
    daySegments,
    drawnSpan,
    isShown,
    layoutOverlaps,
    parseScheduleParams,
    sessionsByStartDay,
    shiftAnchor,
    toDateKey,
    visibleRange,
    weekSegments,
    weekStartDay,
} from './calendar'
import type { MySession } from './types'

// Spec 010 research R4–R6. vite.config.ts runs the tests in Europe/Chisinau: UTC+2 in winter, UTC+3 in
// summer, with clocks moving on the last Sunday of March and of October.

const DAY_MS = 24 * 60 * 60 * 1000

function session(overrides: Partial<MySession> = {}): MySession {
    return {
        id: 's1',
        courseId: 'c1',
        courseTitle: 'Algebra',
        teacherDisplayName: 'Ana Teacher',
        title: 'Lesson 1',
        description: null,
        startsAt: '2026-12-07T08:00:00Z',
        endsAt: '2026-12-07T09:00:00Z',
        status: 'Scheduled',
        liveClassroomId: null,
        isTeaching: false,
        ...overrides,
    }
}

/** A session at local Chisinau winter times on 7 December 2026, e.g. at('10:00', '11:00'). */
function at(id: string, start: string, end: string): MySession {
    const toUtc = (time: string) => new Date(`2026-12-07T${time}:00`).toISOString()

    return session({ id, startsAt: toUtc(start), endsAt: toUtc(end) })
}

function keys(days: Date[]): string[] {
    return days.map(toDateKey)
}

describe('weekStartDay', () => {
    it('uses the language week info', () => {
        expect(weekStartDay('en')).toBe(0)
        expect(weekStartDay('ro')).toBe(1)
        expect(weekStartDay('ru')).toBe(1)
    })

    it('falls back to Monday for a tag it cannot read', () => {
        expect(weekStartDay('not a language!')).toBe(1)
    })
})

describe('visibleRange', () => {
    it('shows 6 full weeks for a month, from the language first day', () => {
        const ro = visibleRange('month', new Date(2026, 11, 15), false, 'ro')
        const en = visibleRange('month', new Date(2026, 11, 15), false, 'en')

        expect(ro.days).toHaveLength(42)
        expect(toDateKey(ro.days[0])).toBe('2026-11-30')
        expect(toDateKey(ro.days[41])).toBe('2027-01-10')
        expect(toDateKey(en.days[0])).toBe('2026-11-29')
    })

    it('asks for one day before the grid and up to the midnight after it', () => {
        const range = visibleRange('month', new Date(2026, 11, 15), false, 'ro')

        expect(range.requestFrom).toBe('2026-11-28T22:00:00.000Z')
        expect(range.requestTo).toBe('2027-01-10T22:00:00.000Z')
        expect(Date.parse(range.requestTo) - Date.parse(range.requestFrom)).toBeLessThanOrEqual(62 * DAY_MS)
    })

    it('shows 7 days for a week and 1 for a narrow week', () => {
        const week = visibleRange('week', new Date(2026, 11, 10), false, 'ro')
        const narrow = visibleRange('week', new Date(2026, 11, 10), true, 'ro')

        expect(keys(week.days)).toEqual([
            '2026-12-07', '2026-12-08', '2026-12-09', '2026-12-10', '2026-12-11', '2026-12-12', '2026-12-13',
        ])
        expect(keys(narrow.days)).toEqual(['2026-12-10'])
        expect(narrow.requestFrom).toBe('2026-12-08T22:00:00.000Z')
        expect(narrow.requestTo).toBe('2026-12-10T22:00:00.000Z')
    })

    it('keeps local midnights across the March clock change', () => {
        const range = visibleRange('week', new Date(2026, 2, 26), false, 'ro')

        expect(keys(range.days)).toEqual([
            '2026-03-23', '2026-03-24', '2026-03-25', '2026-03-26', '2026-03-27', '2026-03-28', '2026-03-29',
        ])
        expect(range.days.every(day => day.getHours() === 0 && day.getMinutes() === 0)).toBe(true)
        // From winter time (UTC+2) to summer time (UTC+3): the range is one hour short of 8 days.
        expect(range.requestFrom).toBe('2026-03-21T22:00:00.000Z')
        expect(range.requestTo).toBe('2026-03-29T21:00:00.000Z')
    })

    it('keeps local midnights across the October clock change', () => {
        const range = visibleRange('week', new Date(2026, 9, 22), false, 'ro')

        expect(toDateKey(range.days[6])).toBe('2026-10-25')
        expect(range.days.every(day => day.getHours() === 0)).toBe(true)
        expect(range.requestFrom).toBe('2026-10-17T21:00:00.000Z')
        expect(range.requestTo).toBe('2026-10-25T22:00:00.000Z')
    })

    it('never asks for more than 62 days, whatever the month', () => {
        for (let month = 0; month < 12; month++) {
            const range = visibleRange('month', new Date(2026, month, 1), false, 'en')

            expect(Date.parse(range.requestTo) - Date.parse(range.requestFrom)).toBeLessThanOrEqual(62 * DAY_MS)
        }
    })
})

describe('shiftAnchor', () => {
    it('moves a month, keeping the day when the month has it', () => {
        expect(toDateKey(shiftAnchor('month', new Date(2026, 0, 31), false, 1))).toBe('2026-02-28')
        expect(toDateKey(shiftAnchor('month', new Date(2026, 0, 15), false, -1))).toBe('2025-12-15')
    })

    it('moves a week, or a day on a narrow screen', () => {
        expect(toDateKey(shiftAnchor('week', new Date(2026, 2, 26), false, 1))).toBe('2026-04-02')
        expect(toDateKey(shiftAnchor('week', new Date(2026, 2, 29), true, 1))).toBe('2026-03-30')
        expect(toDateKey(shiftAnchor('week', new Date(2026, 2, 30), true, -1))).toBe('2026-03-29')
    })
})

describe('daySegments', () => {
    it('cuts a session that crosses midnight into two marked blocks', () => {
        // 23:00 on 7 December to 01:30 on 8 December, local time.
        const crossing = session({ startsAt: '2026-12-07T21:00:00Z', endsAt: '2026-12-07T23:30:00Z' })
        const days = [new Date(2026, 11, 7), new Date(2026, 11, 8), new Date(2026, 11, 9)]

        const segments = daySegments(crossing, days)

        expect(segments).toHaveLength(2)
        expect(segments[0]).toMatchObject({
            startMinute: 23 * 60,
            endMinute: 24 * 60,
            continuesBefore: false,
            continuesAfter: true,
        })
        expect(toDateKey(segments[0].day)).toBe('2026-12-07')
        expect(segments[1]).toMatchObject({
            startMinute: 0,
            endMinute: 90,
            continuesBefore: true,
            continuesAfter: false,
        })
        expect(toDateKey(segments[1].day)).toBe('2026-12-08')
    })

    it('does not add a block on the next day for a session ending at midnight', () => {
        const toMidnight = session({ startsAt: '2026-12-07T21:00:00Z', endsAt: '2026-12-07T22:00:00Z' })

        const segments = daySegments(toMidnight, [new Date(2026, 11, 7), new Date(2026, 11, 8)])

        expect(segments).toHaveLength(1)
        expect(segments[0]).toMatchObject({ startMinute: 23 * 60, endMinute: 24 * 60, continuesAfter: false })
    })

    it('places a session on the day the clocks change by wall-clock time', () => {
        // 10:00–11:00 local on 29 March 2026, already summer time (UTC+3).
        const dstDay = session({ startsAt: '2026-03-29T07:00:00Z', endsAt: '2026-03-29T08:00:00Z' })

        const [segment] = daySegments(dstDay, [new Date(2026, 2, 29)])

        expect(segment).toMatchObject({ startMinute: 600, endMinute: 660 })
    })

    it('draws a block at least 30 minutes tall, inside the day', () => {
        expect(drawnSpan({ startMinute: 600, endMinute: 610 })).toEqual({ top: 600, bottom: 630 })
        expect(drawnSpan({ startMinute: 1430, endMinute: 1440 })).toEqual({ top: 1410, bottom: 1440 })
        expect(drawnSpan({ startMinute: 600, endMinute: 720 })).toEqual({ top: 600, bottom: 720 })
    })
})

describe('layoutOverlaps', () => {
    const day = [new Date(2026, 11, 7)]

    function layout(...sessions: MySession[]) {
        return layoutOverlaps(sessions.flatMap(item => daySegments(item, day)))
    }

    function columnsOf(segments: ReturnType<typeof layout>) {
        return Object.fromEntries(segments.map(segment => [segment.session.id, [segment.column, segment.columns]]))
    }

    it('puts two overlapping sessions side by side', () => {
        const result = layout(at('a', '10:00', '11:00'), at('b', '10:30', '11:30'))

        expect(columnsOf(result)).toEqual({ a: [0, 2], b: [1, 2] })
    })

    it('reuses a free column for three sessions in one group', () => {
        const result = layout(at('a', '10:00', '11:00'), at('b', '10:30', '11:30'), at('c', '11:00', '12:00'))

        expect(columnsOf(result)).toEqual({ a: [0, 2], b: [1, 2], c: [0, 2] })
    })

    it('needs three columns when all three overlap', () => {
        const result = layout(at('a', '10:00', '12:00'), at('b', '10:30', '11:30'), at('c', '11:00', '12:00'))

        expect(columnsOf(result)).toEqual({ a: [0, 3], b: [1, 3], c: [2, 3] })
    })

    it('keeps sessions that do not overlap at full width', () => {
        const result = layout(at('a', '10:00', '11:00'), at('b', '14:00', '15:00'))

        expect(columnsOf(result)).toEqual({ a: [0, 1], b: [0, 1] })
    })

    it('lays out every day of the week on its own', () => {
        const days = [new Date(2026, 11, 7), new Date(2026, 11, 8)]
        const nextDay = session({ id: 'n', startsAt: '2026-12-08T08:15:00Z', endsAt: '2026-12-08T09:15:00Z' })

        const result = weekSegments([at('a', '10:00', '11:00'), nextDay], days)

        expect(result.map(segment => [segment.session.id, segment.columns])).toEqual([['a', 1], ['n', 1]])
    })
})

describe('isShown', () => {
    const now = Date.parse('2026-12-07T10:00:00Z')

    it('shows Live sessions, even past their end', () => {
        expect(isShown(session({ status: 'Live', endsAt: '2026-12-07T09:00:00Z' }), now)).toBe(true)
    })

    it('shows Scheduled sessions until they end', () => {
        expect(isShown(session({ endsAt: '2026-12-07T10:00:01Z' }), now)).toBe(true)
        expect(isShown(session({ endsAt: '2026-12-07T10:00:00Z' }), now)).toBe(false)
    })

    it('hides Completed and Cancelled sessions', () => {
        expect(isShown(session({ status: 'Completed', endsAt: '2026-12-08T10:00:00Z' }), now)).toBe(false)
        expect(isShown(session({ status: 'Cancelled', endsAt: '2026-12-08T10:00:00Z' }), now)).toBe(false)
    })
})

describe('sessionsByStartDay', () => {
    it('groups by local start day, in start order', () => {
        const late = session({ id: 'late', startsAt: '2026-12-07T21:00:00Z', endsAt: '2026-12-07T23:30:00Z' })
        const early = session({ id: 'early' })

        const byDay = sessionsByStartDay([late, early])

        expect(byDay.get('2026-12-07')?.map(item => item.id)).toEqual(['early', 'late'])
        expect(byDay.has('2026-12-08')).toBe(false)
    })
})

describe('parseScheduleParams', () => {
    const today = new Date(2026, 11, 6, 15, 30)

    it('reads the view and the date', () => {
        const params = parseScheduleParams(new URLSearchParams('view=week&date=2026-03-29'), false, today)

        expect(params.view).toBe('week')
        expect(toDateKey(params.anchor)).toBe('2026-03-29')
    })

    it('defaults to month view and today', () => {
        const params = parseScheduleParams(new URLSearchParams(''), false, today)

        expect(params.view).toBe('month')
        expect(params.anchor).toEqual(new Date(2026, 11, 6))
    })

    it('defaults to week view on a narrow screen', () => {
        expect(parseScheduleParams(new URLSearchParams('view=year'), true, today).view).toBe('week')
        expect(parseScheduleParams(new URLSearchParams('view=month'), true, today).view).toBe('month')
    })

    it('ignores dates that are not real days', () => {
        for (const date of ['2026-02-31', '2026-13-01', '7/12/2026', 'tomorrow']) {
            const params = parseScheduleParams(new URLSearchParams({ date }), false, today)

            expect(params.anchor).toEqual(new Date(2026, 11, 6))
        }
    })

    it('keeps the anchor a local midnight', () => {
        expect(addDays(parseScheduleParams(new URLSearchParams(''), false, today).anchor, 0).getHours()).toBe(0)
    })
})
