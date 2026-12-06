import { describe, expect, it } from 'vitest'

import { ApiError } from '../../lib/api-client'
import { joinFailureOf } from './join-errors'

describe('joinFailureOf', () => {
    it('tells a removed participant from someone without access', () => {
        expect(joinFailureOf(new ApiError('x', 403, { title: 'You were removed from this classroom.' }))).toBe('removed')
        expect(joinFailureOf(new ApiError('x', 403, { title: 'Classroom is not available to you.' }))).toBe('noAccess')
    })

    it('maps 404 to not found and 409 to ended', () => {
        expect(joinFailureOf(new ApiError('x', 404))).toBe('notFound')
        expect(joinFailureOf(new ApiError('x', 409))).toBe('ended')
    })

    it('treats network and server failures as a lost connection', () => {
        expect(joinFailureOf(new TypeError('fetch failed'))).toBe('lost')
        expect(joinFailureOf(new ApiError('x', 500))).toBe('lost')
    })
})
