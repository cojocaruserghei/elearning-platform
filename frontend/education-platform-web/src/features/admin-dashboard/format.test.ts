import i18n from 'i18next'
import { beforeEach, describe, expect, it } from 'vitest'

import '../../i18n'
import { formatCount, formatDuration, formatPeriodLabel, formatPeriodTick, formatShare } from './format'

describe('admin dashboard formats', () => {
    beforeEach(async () => {
        await i18n.changeLanguage('en')
    })

    it.each([
        [0, '0 h 0 min'],
        [7200, '2 h 0 min'],
        [45_000, '12 h 30 min'],
        [3599, '1 h 0 min'],
        [4_446_000, '1,235 h 0 min'],
    ])('formats %i seconds', (seconds, expected) => {
        expect(formatDuration(seconds, 'en', i18n.t)).toBe(expected)
    })

    it('translates the duration units', async () => {
        await i18n.changeLanguage('ru')

        expect(formatDuration(45_000, 'ru', i18n.t)).toBe('12 ч 30 мин')
    })

    it('names days, weeks and months', () => {
        expect(formatPeriodLabel('2026-12-07', 'Last30Days', 'en', i18n.t)).toBe('Dec 7, 2026')
        expect(formatPeriodLabel('2026-12-07', 'Last12Weeks', 'en', i18n.t)).toBe('Week of Dec 7, 2026')
        expect(formatPeriodLabel('2026-12-01', 'Last12Months', 'en', i18n.t)).toBe('December 2026')
    })

    it('shortens the axis labels', () => {
        expect(formatPeriodTick('2026-12-07', 'Last12Weeks', 'en')).toBe('Dec 7')
        expect(formatPeriodTick('2026-12-01', 'Last12Months', 'en')).toBe('Dec 2026')
    })

    it('formats numbers for the language', () => {
        expect(formatCount(1_234_567, 'en')).toBe('1,234,567')
        expect(formatCount(1_234_567, 'ro')).toBe('1.234.567')
        expect(formatShare(1, 3, 'en')).toBe('33.3%')
        expect(formatShare(0, 0, 'en')).toBe('0%')
    })
})
