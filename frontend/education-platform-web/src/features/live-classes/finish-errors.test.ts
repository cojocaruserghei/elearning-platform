import { describe, expect, it } from 'vitest'

import { ApiError } from '../../lib/api-client'
import { classifyFinishError, isIgnoredFinishError } from './finish-errors'

const problem = (status: number, title: string) => new ApiError(title, status, { title, status })

describe('classifyFinishError', () => {
    it('reads 404 as already ended', () => {
        expect(classifyFinishError(new ApiError('Not found', 404)).kind).toBe('alreadyEnded')
    })

    it('reads "Session cannot be completed." 409 as already ended', () => {
        expect(classifyFinishError(problem(409, 'Session cannot be completed.')).kind).toBe('alreadyEnded')
    })

    it('reads the concurrent-change 409 as a problem with the usual message', () => {
        const outcome = classifyFinishError(new ApiError('Conflict', 409, {
            title: 'Session was changed by another request.',
            detail: 'The session or its course changed while this request was running, so nothing was saved. Reload and try again.',
        }))

        expect(outcome).toEqual({ kind: 'problem', messageKey: 'sessions.errors.concurrentChange' })
    })

    it('reads 403 as forbidden', () => {
        expect(classifyFinishError(new ApiError('Forbidden', 403))).toEqual({
            kind: 'forbidden',
            messageKey: 'errors.forbidden',
        })
    })

    it('reads anything else as a problem', () => {
        expect(classifyFinishError(new Error('network')).kind).toBe('problem')
    })
})

describe('isIgnoredFinishError', () => {
    it('ignores already-ended after this tab finished the session', () => {
        expect(isIgnoredFinishError(new ApiError('Not found', 404), 's1', new Set(['s1']))).toBe(true)
        expect(isIgnoredFinishError(problem(409, 'Session cannot be completed.'), 's1', new Set(['s1']))).toBe(true)
    })

    it('reports already-ended when another tab or user finished it', () => {
        expect(isIgnoredFinishError(new ApiError('Not found', 404), 's1', new Set(['s2']))).toBe(false)
    })

    it('never ignores a real problem', () => {
        expect(isIgnoredFinishError(problem(409, 'Session was changed by another request.'), 's1', new Set(['s1']))).toBe(false)
    })
})
