import { describe, expect, it } from 'vitest'

import { toCourseRequest, validateCourseForm } from './course-validation'
import type { CourseFormValues } from './types'

const valid: CourseFormValues = { title: 'Algebra', description: '', teacherId: null }

// 007 FR-004, data-model.md CourseFormValues.
describe('validateCourseForm', () => {
    it('accepts a title and no description', () => {
        expect(validateCourseForm(valid, false)).toEqual({})
    })

    it.each(['', '   '])('requires a title: "%s"', title => {
        expect(validateCourseForm({ ...valid, title }, false).title).toBe('courses.form.errors.titleRequired')
    })

    it('allows 200 characters after trimming and rejects 201', () => {
        expect(validateCourseForm({ ...valid, title: `  ${'a'.repeat(200)}  ` }, false).title).toBeUndefined()
        expect(validateCourseForm({ ...valid, title: 'a'.repeat(201) }, false).title)
            .toBe('courses.form.errors.titleTooLong')
    })

    it('counts the Markdown source of the description: 4000 allowed, 4001 rejected', () => {
        expect(validateCourseForm({ ...valid, description: 'a'.repeat(4000) }, false).description).toBeUndefined()
        expect(validateCourseForm({ ...valid, description: 'a'.repeat(4001) }, false).description)
            .toBe('courses.form.errors.descriptionTooLong')
    })

    it('requires a teacher only when asked to (Admin create)', () => {
        expect(validateCourseForm(valid, true).teacherId).toBe('courses.form.errors.teacherRequired')
        expect(validateCourseForm({ ...valid, teacherId: 't-1' }, true).teacherId).toBeUndefined()
        expect(validateCourseForm(valid, false).teacherId).toBeUndefined()
    })
})

describe('toCourseRequest', () => {
    it('trims the title and sends a blank description as null', () => {
        expect(toCourseRequest({ ...valid, title: '  Algebra ', description: '   ' }))
            .toEqual({ title: 'Algebra', description: null })
    })

    it('keeps the description source as typed', () => {
        expect(toCourseRequest({ ...valid, description: '## Week 1\n' }).description).toBe('## Week 1\n')
    })
})
