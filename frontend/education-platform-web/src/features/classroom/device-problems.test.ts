import { describe, expect, it } from 'vitest'

import { deviceProblemOf, livekitIdentityOf } from './device-problems'

function named(name: string): Error {
    const error = new Error('device error')
    error.name = name
    return error
}

describe('deviceProblemOf', () => {
    it.each([
        ['NotAllowedError', 'denied'],
        ['NotReadableError', 'busy'],
        ['NotFoundError', 'missing'],
        ['OverconstrainedError', 'missing'],
    ])('maps %s to %s', (name, problem) => {
        expect(deviceProblemOf(named(name))).toBe(problem)
    })

    it('ignores other errors', () => {
        expect(deviceProblemOf(named('TypeError'))).toBeNull()
        expect(deviceProblemOf('text')).toBeNull()
    })
})

describe('livekitIdentityOf', () => {
    it('drops the dashes like Guid.ToString("N")', () => {
        expect(livekitIdentityOf('0F8FAD5B-D9CB-469F-A165-70867728950E')).toBe('0f8fad5bd9cb469fa16570867728950e')
    })
})
