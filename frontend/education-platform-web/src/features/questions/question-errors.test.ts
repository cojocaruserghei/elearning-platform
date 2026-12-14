import { describe, expect, it } from 'vitest'

import en from '../../i18n/locales/en/translation.json'
import { ApiError } from '../../lib/api-client'
import { getQuestionErrorKey, isQuestionGone } from './question-errors'

// 029 contracts/questions-ui.md "Failures".

const text = (key: string) =>
    key.split('.').reduce<unknown>((node, part) => (node as Record<string, unknown> | undefined)?.[part], en)

describe('getQuestionErrorKey', () => {
    it.each([
        [404, 'NotFound', 'questions.errors.gone'],
        [403, 'NotEnrolled', 'questions.errors.notEnrolled'],
        [409, 'CourseNotPublished', 'questions.errors.notPublished'],
        [409, 'CourseArchived', 'questions.errors.archived'],
        [409, 'TooManyWaiting', 'questions.errors.tooManyWaiting'],
        [409, 'StudentNotEnrolled', 'questions.errors.studentLeft'],
        [409, 'TooManyInRow', 'questions.errors.tooManyInRow'],
        [409, 'NewMessage', 'questions.errors.newMessage'],
        [400, 'InvalidSource', 'questions.errors.invalidSource'],
        [400, 'InvalidSourceTime', 'questions.errors.sourceTimeTooLong'],
        [409, 'SomethingNew', 'common.unexpectedError'],
        [409, 'constructor', 'common.unexpectedError'],
        [400, undefined, 'errors.validation'],
        [404, undefined, 'questions.errors.gone'],
        [429, undefined, 'errors.tooManyRequests'],
        [500, undefined, 'common.unexpectedError'],
    ])('maps %s %s', (status, error, key) => {
        expect(getQuestionErrorKey(new ApiError('x', status, { error }))).toBe(key)
        expect(text(key)).toBeTypeOf('string')
    })

    it('handles a failure without an answer', () => {
        expect(getQuestionErrorKey(new TypeError('Failed to fetch'))).toBe('common.unexpectedError')
        expect(getQuestionErrorKey(new ApiError('x', 502, null))).toBe('common.unexpectedError')
    })
})

describe('isQuestionGone', () => {
    it('is true only for a 404', () => {
        expect(isQuestionGone(new ApiError('x', 404))).toBe(true)
        expect(isQuestionGone(new ApiError('x', 403))).toBe(false)
        expect(isQuestionGone(new Error('x'))).toBe(false)
    })
})
