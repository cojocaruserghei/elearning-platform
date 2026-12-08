import { useEffect, useState } from 'react'
import { useTranslation } from 'react-i18next'

import {
    EMPTY_STUDENT_FILTERS,
    SEARCH_DELAY_MS,
    hasStudentFilters,
    type StudentsFilterValues,
} from '../filters'
import type { StudentStatusFilter, TeacherCourseOption } from '../types'

interface StudentsFiltersProps {
    value: StudentsFilterValues
    courses: TeacherCourseOption[]
    onChange: (value: StudentsFilterValues) => void
}

const STATUSES: StudentStatusFilter[] = ['all', 'enrolled', 'left']
const selectClass = 'rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-700'

/** 018 contracts/ui.md "StudentsPage" toolbar. The search is debounced; the selects apply at once. */
export function StudentsFilters({ value, courses, onChange }: StudentsFiltersProps) {
    const { t } = useTranslation()
    const [search, setSearch] = useState(value.search)
    const [appliedSearch, setAppliedSearch] = useState(value.search)

    // Follow outside changes, such as Clear filters, without undoing what the user is typing.
    if (value.search !== appliedSearch) {
        setAppliedSearch(value.search)
        if (search.trim() !== value.search) {
            setSearch(value.search)
        }
    }

    useEffect(() => {
        const trimmed = search.trim()
        if (trimmed === value.search) {
            return
        }

        const timer = window.setTimeout(() => onChange({ ...value, search: trimmed }), SEARCH_DELAY_MS)
        return () => window.clearTimeout(timer)
    }, [search, value, onChange])

    return (
        <div className="flex flex-col gap-3 sm:flex-row sm:items-center">
            <label className="flex-1">
                <span className="sr-only">{t('students.search')}</span>
                <input
                    type="search"
                    value={search}
                    onChange={event => setSearch(event.target.value)}
                    placeholder={t('students.searchPlaceholder')}
                    maxLength={100}
                    className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
                />
            </label>
            <label>
                <span className="sr-only">{t('students.courseFilter')}</span>
                <select
                    value={value.courseId}
                    onChange={event => onChange({ ...value, courseId: event.target.value })}
                    className={selectClass}
                >
                    <option value="">{t('students.allCourses')}</option>
                    {courses.map(course => (
                        <option key={course.courseId} value={course.courseId}>
                            {course.status === 'Archived'
                                ? t('students.archivedOption', { title: course.title })
                                : course.title}
                        </option>
                    ))}
                </select>
            </label>
            <label>
                <span className="sr-only">{t('students.statusFilter')}</span>
                <select
                    value={value.status}
                    onChange={event => onChange({ ...value, status: event.target.value as StudentStatusFilter })}
                    className={selectClass}
                >
                    {STATUSES.map(status => (
                        <option key={status} value={status}>{t(`students.statuses.${status}`)}</option>
                    ))}
                </select>
            </label>
            {hasStudentFilters(value) && (
                <button
                    type="button"
                    onClick={() => onChange(EMPTY_STUDENT_FILTERS)}
                    className="text-sm font-medium text-sky-700 hover:underline"
                >
                    {t('students.clearFilters')}
                </button>
            )}
        </div>
    )
}
