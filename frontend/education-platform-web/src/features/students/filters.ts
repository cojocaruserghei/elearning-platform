import type { StudentStatusFilter } from './types'

export const SEARCH_DELAY_MS = 300

export interface StudentsFilterValues {
    search: string
    courseId: string
    status: StudentStatusFilter
}

export const EMPTY_STUDENT_FILTERS: StudentsFilterValues = { search: '', courseId: '', status: 'all' }

export function hasStudentFilters(values: StudentsFilterValues): boolean {
    return values.search !== '' || values.courseId !== '' || values.status !== 'all'
}
