import { describe, expect, it } from 'vitest'

import { validateChangeReason, validateSessionForm, type SessionFormValues } from './session-validation'

// vite.config.ts runs tests in Europe/Chisinau (UTC+2 in December).
const now = new Date('2026-12-05T10:00:00Z') // 12:00 local

const valid: SessionFormValues = {
    title: 'Week 1',
    description: '',
    startsAtLocal: '2026-12-06T10:00',
    endsAtLocal: '2026-12-06T11:00',
}

// data-model.md SessionFormValues and ChangeReason.
describe('validateSessionForm', () => {
    it('accepts a valid session', () => {
        expect(validateSessionForm(valid, now)).toEqual({})
    })

    it('requires a title of at most 200 characters after trimming', () => {
        expect(validateSessionForm({ ...valid, title: '  ' }, now).title).toBe('sessions.form.errors.titleRequired')
        expect(validateSessionForm({ ...valid, title: 'a'.repeat(200) }, now).title).toBeUndefined()
        expect(validateSessionForm({ ...valid, title: 'a'.repeat(201) }, now).title).toBe('sessions.form.errors.titleTooLong')
    })

    it('limits the description source to 4000 characters', () => {
        expect(validateSessionForm({ ...valid, description: 'a'.repeat(4000) }, now).description).toBeUndefined()
        expect(validateSessionForm({ ...valid, description: 'a'.repeat(4001) }, now).description)
            .toBe('sessions.form.errors.descriptionTooLong')
    })

    it('rejects a start in the past, compared in local time', () => {
        // 11:59 local is 09:59 UTC, one minute before now.
        expect(validateSessionForm({ ...valid, startsAtLocal: '2026-12-05T11:59' }, now).startsAtLocal)
            .toBe('sessions.form.errors.startInPast')
        expect(validateSessionForm({ ...valid, startsAtLocal: '2026-12-05T12:00', endsAtLocal: '2026-12-05T13:00' }, now))
            .toEqual({})
    })

    it('requires both times', () => {
        const errors = validateSessionForm({ ...valid, startsAtLocal: '', endsAtLocal: '' }, now)
        expect(errors.startsAtLocal).toBe('sessions.form.errors.startRequired')
        expect(errors.endsAtLocal).toBe('sessions.form.errors.endRequired')
    })

    it('rejects an end equal to or before the start', () => {
        expect(validateSessionForm({ ...valid, endsAtLocal: valid.startsAtLocal }, now).endsAtLocal)
            .toBe('sessions.form.errors.endBeforeStart')
        expect(validateSessionForm({ ...valid, endsAtLocal: '2026-12-06T09:00' }, now).endsAtLocal)
            .toBe('sessions.form.errors.endBeforeStart')
    })

    it('skips the times when editing only the details', () => {
        expect(validateSessionForm({ ...valid, startsAtLocal: '', endsAtLocal: '' }, now, { withTimes: false }))
            .toEqual({})
    })
})

describe('validateChangeReason', () => {
    it.each(['', '   '])('requires a reason: "%s"', reason => {
        expect(validateChangeReason(reason)).toBe('sessions.reason.errors.required')
    })

    it('allows 500 characters after trimming and rejects 501', () => {
        expect(validateChangeReason(` ${'a'.repeat(500)} `)).toBeNull()
        expect(validateChangeReason('a'.repeat(501))).toBe('sessions.reason.errors.tooLong')
    })
})
