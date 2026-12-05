import { describe, expect, it } from 'vitest'

import { rosterDisplayStatus } from './types'

describe('rosterDisplayStatus', () => {
    it('shows an active enrollment as Active', () => {
        expect(rosterDisplayStatus({ status: 'Active', isBlocked: false })).toBe('Active')
    })

    it('shows a withdrawal by the student as Withdrawn', () => {
        expect(rosterDisplayStatus({ status: 'Withdrawn', isBlocked: false })).toBe('Withdrawn')
    })

    it('shows a blocked withdrawal as Removed', () => {
        expect(rosterDisplayStatus({ status: 'Withdrawn', isBlocked: true })).toBe('Removed')
    })
})
