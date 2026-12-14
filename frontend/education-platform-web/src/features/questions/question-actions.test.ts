import { describe, expect, it } from 'vitest'

import { getQuestionActions, studentWritingOff } from './question-actions'

// 029 contracts/questions-ui.md "Conversation" item 4.

const student = (isEnrolled: boolean) => ({ id: 's', displayName: 'Ana', isEnrolled })
const waiting = { status: 'Waiting', hasReply: false, student: null } as const

describe('getQuestionActions', () => {
    it.each([
        ['Published', true, null, true, true],
        ['Draft', false, 'notPublished', true, true],
        ['Archived', false, 'archived', false, false],
    ] as const)('student in a %s course', (status, write, writingOff, resolve, remove) => {
        expect(getQuestionActions(waiting, status, 'student'))
            .toEqual({ write, writingOff, resolve, remove, correct: false })
    })

    it('a student cannot delete after a reply, nor resolve twice', () => {
        const actions = getQuestionActions({ status: 'Resolved', hasReply: true, student: null }, 'Published', 'student')

        expect(actions).toMatchObject({ write: true, resolve: false, remove: false })
    })

    it.each([
        ['Published', true, true, null],
        ['Draft', true, true, null],
        ['Archived', true, false, 'archived'],
        ['Published', false, false, 'studentLeft'],
        ['Archived', false, false, 'archived'],
    ] as const)('teacher in a %s course, student enrolled: %s', (status, enrolled, allowed, writingOff) => {
        expect(getQuestionActions({ ...waiting, student: student(enrolled) }, status, 'teacher'))
            .toEqual({ write: allowed, writingOff, resolve: allowed, correct: allowed, remove: false })
    })
})

describe('studentWritingOff', () => {
    it('is null only in a Published course', () => {
        expect(studentWritingOff('Published')).toBeNull()
        expect(studentWritingOff('Draft')).toBe('notPublished')
        expect(studentWritingOff('Archived')).toBe('archived')
    })
})
