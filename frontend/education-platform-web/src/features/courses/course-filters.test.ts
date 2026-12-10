import { describe, expect, it } from 'vitest'

import {
    clearCourseFilters,
    EMPTY_COURSE_FILTERS,
    hasCourseFilters,
    readCourseFilters,
    toCourseListParams,
    writeCourseFilters,
} from './course-filters'

const teacherId = '5d9e3c2a-1b2c-4d5e-8f90-123456789abc'

describe('readCourseFilters', () => {
    it('reads every filter and the page', () => {
        const result = readCourseFilters(
            new URLSearchParams(`search=alg&status=Draft&teacherId=${teacherId}&sort=oldest&page=2`),
        )

        expect(result).toEqual({
            filters: { search: 'alg', status: 'Draft', teacherId, sort: 'oldest' },
            page: 2,
        })
    })

    it('returns no filters and page 1 for an empty address', () => {
        expect(readCourseFilters(new URLSearchParams())).toEqual({
            filters: EMPTY_COURSE_FILTERS,
            page: 1,
        })
    })

    it('drops values the API would refuse', () => {
        const result = readCourseFilters(
            new URLSearchParams('status=Bogus&teacherId=not-a-guid&sort=popular&page=-3'),
        )

        expect(result).toEqual({ filters: EMPTY_COURSE_FILTERS, page: 1 })
    })

    it('drops the empty GUID as a teacher', () => {
        const result = readCourseFilters(
            new URLSearchParams('teacherId=00000000-0000-0000-0000-000000000000'),
        )

        expect(result.filters.teacherId).toBeNull()
    })

    it('cuts the search to 200 characters', () => {
        const result = readCourseFilters(new URLSearchParams(`search=${'a'.repeat(250)}`))

        expect(result.filters.search).toHaveLength(200)
    })
})

describe('writeCourseFilters', () => {
    it('writes the filters and drops the page when it is 1', () => {
        const params = writeCourseFilters({ search: ' alg ', status: 'Published', teacherId, sort: 'oldest' })

        expect(params.toString()).toBe(`search=alg&status=Published&teacherId=${teacherId}&sort=oldest`)
    })

    it('leaves out the default order', () => {
        expect(writeCourseFilters({ ...EMPTY_COURSE_FILTERS, sort: 'newest' }, 2).toString()).toBe('page=2')
    })

    it('drops the page when only the order changes', () => {
        expect(writeCourseFilters({ ...EMPTY_COURSE_FILTERS, sort: 'oldest' }).toString()).toBe('sort=oldest')
    })

    it('keeps a later page', () => {
        expect(writeCourseFilters(EMPTY_COURSE_FILTERS, 3).toString()).toBe('page=3')
    })

    it('round-trips through readCourseFilters', () => {
        const filters = { search: '100% _sure', status: 'Archived' as const, teacherId, sort: 'oldest' as const }

        expect(readCourseFilters(writeCourseFilters(filters, 2))).toEqual({ filters, page: 2 })
    })
})

describe('hasCourseFilters and toCourseListParams', () => {
    it('treats a blank search as no filter', () => {
        expect(hasCourseFilters({ ...EMPTY_COURSE_FILTERS, search: '   ' })).toBe(false)
        expect(toCourseListParams({ ...EMPTY_COURSE_FILTERS, search: '   ' }, true)).toEqual({
            search: undefined,
            status: undefined,
            teacherId: undefined,
            sort: undefined,
        })
    })

    it('sends the given filters to an Admin', () => {
        expect(hasCourseFilters({ ...EMPTY_COURSE_FILTERS, status: 'Draft' })).toBe(true)
        expect(toCourseListParams({ search: ' alg', status: 'Draft', teacherId, sort: 'oldest' }, true)).toEqual({
            search: 'alg',
            status: 'Draft',
            teacherId,
            sort: 'oldest',
        })
    })

    it('leaves out status and teacher for other roles', () => {
        expect(toCourseListParams({ search: 'alg', status: 'Draft', teacherId, sort: 'newest' }, false)).toEqual({
            search: 'alg',
            status: undefined,
            teacherId: undefined,
            sort: undefined,
        })
    })

    it('does not count the order as a filter', () => {
        expect(hasCourseFilters({ ...EMPTY_COURSE_FILTERS, sort: 'oldest' })).toBe(false)
    })

    it('clears the filters but keeps the order', () => {
        expect(clearCourseFilters({ search: 'alg', status: 'Draft', teacherId, sort: 'oldest' }))
            .toEqual({ ...EMPTY_COURSE_FILTERS, sort: 'oldest' })
    })
})

// 027 FR-017: the inactive-teacher filter is in the address and applies to Admins only.
describe('inactiveTeacher', () => {
    it('round-trips through the address and counts as a filter', () => {
        const filters = { ...EMPTY_COURSE_FILTERS, inactiveTeacher: true }

        expect(writeCourseFilters(filters).get('inactiveTeacher')).toBe('true')
        expect(readCourseFilters(writeCourseFilters(filters))).toEqual({ filters, page: 1 })
        expect(hasCourseFilters(filters)).toBe(true)
    })

    it('is sent for Admins only', () => {
        const filters = { ...EMPTY_COURSE_FILTERS, inactiveTeacher: true }

        expect(toCourseListParams(filters, true).inactiveTeacher).toBe(true)
        expect(toCourseListParams(filters, false).inactiveTeacher).toBeUndefined()
    })
})
