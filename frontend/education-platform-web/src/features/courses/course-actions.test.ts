import { describe, expect, it } from 'vitest'

import { canManageCourse, getCourseActions, type CourseViewer } from './course-actions'
import type { CourseStatus } from './types'

const ownerId = 'teacher-1'
const owner: CourseViewer = { id: ownerId, isAdmin: false }
const admin: CourseViewer = { id: 'admin-1', isAdmin: true }
const otherTeacher: CourseViewer = { id: 'teacher-2', isAdmin: false }

const course = (status: CourseStatus) => ({ teacherId: ownerId, status })

// data-model.md "Course actions" (research R14).
describe('getCourseActions', () => {
    it.each<[CourseStatus, CourseViewer, string[]]>([
        ['Draft', owner, ['edit', 'publish', 'archive', 'delete']],
        ['Draft', admin, ['edit', 'publish', 'archive', 'delete']],
        ['Published', owner, ['edit', 'unpublish', 'archive']],
        ['Published', admin, ['edit', 'unpublish', 'archive']],
        ['Archived', owner, []],
        ['Archived', admin, ['restore']],
        ['Draft', otherTeacher, []],
        ['Published', otherTeacher, []],
        ['Archived', otherTeacher, []],
    ])('%s for %o', (status, viewer, expected) => {
        expect(getCourseActions(course(status), viewer)).toEqual(expected)
    })

    it('never offers delete outside Draft (FR-007)', () => {
        for (const status of ['Published', 'Archived'] as const) {
            expect(getCourseActions(course(status), admin)).not.toContain('delete')
        }
    })
})

describe('canManageCourse', () => {
    it('allows the owner and Admins only', () => {
        expect(canManageCourse(course('Draft'), owner)).toBe(true)
        expect(canManageCourse(course('Draft'), admin)).toBe(true)
        expect(canManageCourse(course('Draft'), otherTeacher)).toBe(false)
    })
})
