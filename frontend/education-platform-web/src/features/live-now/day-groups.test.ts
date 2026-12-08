import { describe, expect, it } from 'vitest'

import { canStart, durationLabel, formatHours, groupByDay, localDateKey } from './day-groups'

// 018 FR-006, research R3 and contracts/ui.md. Local times, so the tests hold in any time zone.
const at = (day: number, hour: number, minute = 0) => new Date(2026, 11, day, hour, minute).toISOString()
const now = new Date(2026, 11, 7, 10, 0).getTime()

describe('groupByDay', () => {
    it('groups by local start date in start order and names today and tomorrow', () => {
        const items = [
            { id: 'later', startsAt: at(10, 9) },
            { id: 'tomorrow', startsAt: at(8, 14) },
            { id: 'today-2', startsAt: at(7, 16) },
            { id: 'today-1', startsAt: at(7, 11) },
        ]

        const groups = groupByDay(items, now)

        expect(groups.map(group => group.relative)).toEqual(['today', 'tomorrow', null])
        expect(groups.map(group => group.items.map(item => item.id))).toEqual([
            ['today-1', 'today-2'],
            ['tomorrow'],
            ['later'],
        ])
        expect(localDateKey(groups[2]!.date)).toBe('2026-12-10')
    })

    it('returns no groups for no items', () => {
        expect(groupByDay([], now)).toEqual([])
    })
})

describe('formatHours', () => {
    it('shows start and end hours', () => {
        expect(formatHours(at(7, 14), at(7, 15, 30), 'en-GB')).toBe('14:00–15:30')
    })

    it('adds the end date when the session ends on a later local date', () => {
        expect(formatHours(at(9, 23), at(10, 1), 'en-GB')).toBe('23:00–01:00 (10 Dec)')
    })
})

describe('durationLabel', () => {
    it('picks hours and minutes, hours only, or minutes only', () => {
        expect(durationLabel(at(7, 14), at(7, 15, 30))).toEqual({
            key: 'liveNow.upcoming.durationHoursMinutes',
            values: { hours: 1, minutes: 30 },
        })
        expect(durationLabel(at(7, 14), at(7, 16))).toEqual({ key: 'liveNow.upcoming.durationHours', values: { hours: 2 } })
        expect(durationLabel(at(7, 14), at(7, 14, 45))).toEqual({ key: 'liveNow.upcoming.durationMinutes', values: { minutes: 45 } })
    })
})

describe('canStart', () => {
    const opensAt = new Date(now).toISOString()

    it('is true only for a taught session once its window has opened', () => {
        expect(canStart({ isTeaching: true, startWindowOpensAt: opensAt }, now)).toBe(true)
        expect(canStart({ isTeaching: true, startWindowOpensAt: opensAt }, now - 1)).toBe(false)
        expect(canStart({ isTeaching: false, startWindowOpensAt: opensAt }, now + 60_000)).toBe(false)
    })
})
