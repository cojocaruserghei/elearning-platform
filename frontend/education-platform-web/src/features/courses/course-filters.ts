import type { CourseListSort, CourseStatus, GetCoursesParams } from './types'

// 016 contracts/admin-ui.md "Courses page": the filters live in the address,
// e.g. /courses?search=alg&sort=oldest&status=Draft&teacherId=<id>&page=2.
// 020: every role gets the search and the order; status and teacher stay Admin-only.
// 027 FR-017: Admins also get inactiveTeacher=true, courses whose teacher is deactivated.

export const COURSE_STATUSES: CourseStatus[] = ['Draft', 'Published', 'Archived']

export const COURSE_SORTS: CourseListSort[] = ['newest', 'oldest']

export const DEFAULT_COURSE_SORT: CourseListSort = 'newest'

export const COURSE_SEARCH_MAX_LENGTH = 200

export interface CourseFilters {
    search: string
    status: CourseStatus | null
    teacherId: string | null
    sort: CourseListSort
    /** 027: only courses whose teacher is inactive; left out when off. */
    inactiveTeacher?: boolean
}

export const EMPTY_COURSE_FILTERS: CourseFilters = {
    search: '',
    status: null,
    teacherId: null,
    sort: DEFAULT_COURSE_SORT,
}

/** Clear filters: the search, status and teacher go, the order stays (020 contracts/ui.md). */
export function clearCourseFilters(filters: CourseFilters): CourseFilters {
    return { ...EMPTY_COURSE_FILTERS, sort: filters.sort }
}

const GUID_PATTERN = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i
const EMPTY_GUID = '00000000-0000-0000-0000-000000000000'

function readStatus(value: string | null): CourseStatus | null {
    return COURSE_STATUSES.find(status => status === value) ?? null
}

function readSort(value: string | null): CourseListSort {
    return COURSE_SORTS.find(sort => sort === value) ?? DEFAULT_COURSE_SORT
}

function readTeacherId(value: string | null): string | null {
    return value && GUID_PATTERN.test(value) && value !== EMPTY_GUID ? value : null
}

function readPage(value: string | null): number {
    const page = Number(value)

    return Number.isInteger(page) && page >= 1 ? page : 1
}

/** Reads the filters and page from the address, dropping values the API would refuse. */
export function readCourseFilters(searchParams: URLSearchParams): { filters: CourseFilters, page: number } {
    return {
        filters: {
            search: (searchParams.get('search') ?? '').slice(0, COURSE_SEARCH_MAX_LENGTH),
            status: readStatus(searchParams.get('status')),
            teacherId: readTeacherId(searchParams.get('teacherId')),
            sort: readSort(searchParams.get('sort')),
            ...(searchParams.get('inactiveTeacher') === 'true' ? { inactiveTeacher: true } : {}),
        },
        page: readPage(searchParams.get('page')),
    }
}

/** Writes the filters and page to the address; empty values, the default order and page 1 are left out. */
export function writeCourseFilters(filters: CourseFilters, page = 1): URLSearchParams {
    const searchParams = new URLSearchParams()
    const search = filters.search.trim()

    if (search) {
        searchParams.set('search', search)
    }

    if (filters.status) {
        searchParams.set('status', filters.status)
    }

    if (filters.teacherId) {
        searchParams.set('teacherId', filters.teacherId)
    }

    if (filters.sort !== DEFAULT_COURSE_SORT) {
        searchParams.set('sort', filters.sort)
    }

    if (filters.inactiveTeacher) {
        searchParams.set('inactiveTeacher', 'true')
    }

    if (page > 1) {
        searchParams.set('page', String(page))
    }

    return searchParams
}

/** Whether anything narrows the list. The order doesn't. */
export function hasCourseFilters(filters: CourseFilters): boolean {
    return Boolean(filters.search.trim() || filters.status || filters.teacherId || filters.inactiveTeacher)
}

/**
 * The list request for these filters. Status and teacher apply to Admins only; for other roles they are
 * left out even when the address has them (020 spec "Roles & Access").
 */
export function toCourseListParams(
    filters: CourseFilters,
    isAdmin: boolean,
): Pick<GetCoursesParams, 'search' | 'status' | 'teacherId' | 'sort' | 'inactiveTeacher'> {
    return {
        search: filters.search.trim() || undefined,
        status: isAdmin ? filters.status ?? undefined : undefined,
        teacherId: isAdmin ? filters.teacherId ?? undefined : undefined,
        sort: filters.sort === DEFAULT_COURSE_SORT ? undefined : filters.sort,
        inactiveTeacher: isAdmin && filters.inactiveTeacher ? true : undefined,
    }
}
