import { describe, expect, it } from 'vitest'

import {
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
            new URLSearchParams(`search=alg&status=Draft&teacherId=${teacherId}&page=2`),
        )

        expect(result).toEqual({
            filters: { search: 'alg', status: 'Draft', teacherId },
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
            new URLSearchParams('status=Bogus&teacherId=not-a-guid&page=-3'),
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
        const params = writeCourseFilters({ search: ' alg ', status: 'Published', teacherId })

        expect(params.toString()).toBe(`search=alg&status=Published&teacherId=${teacherId}`)
    })

    it('keeps a later page', () => {
        expect(writeCourseFilters(EMPTY_COURSE_FILTERS, 3).toString()).toBe('page=3')
    })

    it('round-trips through readCourseFilters', () => {
        const filters = { search: '100% _sure', status: 'Archived' as const, teacherId }

        expect(readCourseFilters(writeCourseFilters(filters, 2))).toEqual({ filters, page: 2 })
    })
})

describe('hasCourseFilters and toCourseListParams', () => {
    it('treats a blank search as no filter', () => {
        expect(hasCourseFilters({ ...EMPTY_COURSE_FILTERS, search: '   ' })).toBe(false)
        expect(toCourseListParams({ ...EMPTY_COURSE_FILTERS, search: '   ' })).toEqual({
            search: undefined,
            status: undefined,
            teacherId: undefined,
        })
    })

    it('sends the given filters', () => {
        expect(hasCourseFilters({ ...EMPTY_COURSE_FILTERS, status: 'Draft' })).toBe(true)
        expect(toCourseListParams({ search: ' alg', status: 'Draft', teacherId })).toEqual({
            search: 'alg',
            status: 'Draft',
            teacherId,
        })
    })
})
