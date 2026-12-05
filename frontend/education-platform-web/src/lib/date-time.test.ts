import { describe, expect, it } from 'vitest'

import { formatSessionTime, toLocalInputValue, toUtcIso } from './date-time'

// 007 FR-008, research R7. vite.config.ts runs the tests in Europe/Chisinau.
describe('date-time', () => {
    it('runs in the fixed test time zone', () => {
        expect(Intl.DateTimeFormat().resolvedOptions().timeZone).toBe('Europe/Chisinau')
    })

    it('formats a session time with its zone, without throwing', () => {
        const text = formatSessionTime('2026-12-06T08:00:00Z', 'en')

        expect(text).toContain('2026')
        expect(text).toContain('10:00')
        expect(text).toMatch(/GMT\+2|EET/)
    })

    it('converts a local winter time to UTC', () => {
        // Chisinau is UTC+2 in winter.
        expect(toUtcIso('2026-12-06T10:00')).toBe('2026-12-06T08:00:00.000Z')
    })

    it('converts a local summer time to UTC', () => {
        // UTC+3 in summer.
        expect(toUtcIso('2026-07-01T10:30')).toBe('2026-07-01T07:30:00.000Z')
    })

    it('converts a UTC time back to the datetime-local format', () => {
        expect(toLocalInputValue('2026-12-06T08:00:00Z')).toBe('2026-12-06T10:00')
    })

    it('round-trips', () => {
        expect(toLocalInputValue(toUtcIso('2026-03-15T23:45'))).toBe('2026-03-15T23:45')
    })

    it('returns an empty string for an invalid local value', () => {
        expect(toUtcIso('')).toBe('')
        expect(toUtcIso('not a date')).toBe('')
    })
})
