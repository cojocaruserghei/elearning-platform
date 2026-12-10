import { useEffect, useId, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { ChevronDown, Search } from 'lucide-react'

import { useTeachers } from '../../users/hooks/use-teachers'
import type { TeacherOption } from '../../users/types'
import {
    COURSE_SEARCH_MAX_LENGTH,
    COURSE_SORTS,
    COURSE_STATUSES,
    type CourseFilters as CourseFilterValues,
} from '../course-filters'
import type { CourseListSort, CourseStatus } from '../types'

const SEARCH_DELAY_MS = 300

interface CourseFiltersProps {
    filters: CourseFilterValues
    onChange: (filters: CourseFilterValues) => void
    /** The status select and the teacher combobox, for Admins only (016). */
    showAdminFilters: boolean
}

/**
 * The filter bar on /courses (020 contracts/ui.md "Courses page"): a search by title or teacher applied 300 ms
 * after the last keystroke and the order, for every role; Admins also get a status select and a teacher
 * combobox (016 contracts/admin-ui.md, research R7).
 */
export function CourseFilters({ filters, onChange, showAdminFilters }: CourseFiltersProps) {
    const { t } = useTranslation()
    const [search, setSearch] = useState(filters.search)
    const latest = useRef({ filters, onChange })

    useEffect(() => {
        latest.current = { filters, onChange }
    })

    const [syncedSearch, setSyncedSearch] = useState(filters.search)

    // The address can change from outside (Clear filters, back button): follow it.
    if (filters.search !== syncedSearch) {
        setSyncedSearch(filters.search)
        setSearch(filters.search)
    }

    useEffect(() => {
        if (search.trim() === latest.current.filters.search.trim()) {
            return
        }

        const timer = window.setTimeout(() => {
            latest.current.onChange({ ...latest.current.filters, search })
        }, SEARCH_DELAY_MS)

        return () => window.clearTimeout(timer)
    }, [search])

    return (
        <div className="flex flex-col gap-3 rounded-xl border border-slate-200 bg-white p-4 md:flex-row md:items-end">
            <label className="flex-1 space-y-1">
                <span className="text-sm font-medium text-slate-700">{t('courses.filters.search')}</span>
                <span className="relative block">
                    <Search aria-hidden="true" className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-slate-400" />
                    <input
                        type="search"
                        value={search}
                        maxLength={COURSE_SEARCH_MAX_LENGTH}
                        onChange={event => setSearch(event.target.value)}
                        placeholder={t('courses.filters.searchPlaceholder')}
                        className="block w-full rounded-lg border border-slate-300 py-2 pr-3 pl-9 text-sm focus:border-blue-500 focus:ring-2 focus:ring-blue-200 focus:outline-none"
                    />
                </span>
            </label>

            {showAdminFilters && (
                <>
                    <label className="space-y-1 md:w-48">
                        <span className="text-sm font-medium text-slate-700">{t('courses.filters.status')}</span>
                        <select
                            value={filters.status ?? ''}
                            onChange={event => onChange({
                                ...filters,
                                status: (event.target.value || null) as CourseStatus | null,
                            })}
                            className="block w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm focus:border-blue-500 focus:ring-2 focus:ring-blue-200 focus:outline-none"
                        >
                            <option value="">{t('courses.filters.allStatuses')}</option>
                            {COURSE_STATUSES.map(status => (
                                <option key={status} value={status}>{t(`status.${status.toLowerCase()}`)}</option>
                            ))}
                        </select>
                    </label>

                    <TeacherFilter
                        teacherId={filters.teacherId}
                        onChange={teacherId => onChange({ ...filters, teacherId })}
                    />

                    {/* 027 FR-017: courses whose teacher is deactivated. */}
                    <label className="flex items-center gap-2 py-2 text-sm text-slate-700 md:self-end">
                        <input
                            type="checkbox"
                            checked={filters.inactiveTeacher ?? false}
                            onChange={event => onChange({
                                ...filters,
                                inactiveTeacher: event.target.checked || undefined,
                            })}
                            className="size-4 rounded border-slate-300 text-blue-600 focus:ring-blue-200"
                        />
                        {t('courses.filters.inactiveTeacherOnly')}
                    </label>
                </>
            )}

            <label className="space-y-1 md:w-44">
                <span className="text-sm font-medium text-slate-700">{t('courses.sort.label')}</span>
                <select
                    value={filters.sort}
                    onChange={event => onChange({ ...filters, sort: event.target.value as CourseListSort })}
                    className="block w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm focus:border-blue-500 focus:ring-2 focus:ring-blue-200 focus:outline-none"
                >
                    {COURSE_SORTS.map(sort => (
                        <option key={sort} value={sort}>{t(`courses.sort.${sort}`)}</option>
                    ))}
                </select>
            </label>
        </div>
    )
}

interface TeacherFilterProps {
    teacherId: string | null
    onChange: (teacherId: string | null) => void
}

function TeacherFilter({ teacherId, onChange }: TeacherFilterProps) {
    const { t } = useTranslation()
    const id = useId()
    const [open, setOpen] = useState(false)
    const [search, setSearch] = useState('')
    const [debouncedSearch, setDebouncedSearch] = useState('')
    const [chosen, setChosen] = useState<TeacherOption | null>(null)
    const containerRef = useRef<HTMLDivElement>(null)

    useEffect(() => {
        const timer = window.setTimeout(() => setDebouncedSearch(search), SEARCH_DELAY_MS)
        return () => window.clearTimeout(timer)
    }, [search])

    useEffect(() => {
        if (!open) {
            return
        }

        const closeOnOutsideClick = (event: MouseEvent) => {
            if (!containerRef.current?.contains(event.target as Node)) {
                setOpen(false)
            }
        }

        document.addEventListener('mousedown', closeOnOutsideClick)
        return () => document.removeEventListener('mousedown', closeOnOutsideClick)
    }, [open])

    // Names a teacher chosen earlier or read from the address (research R7).
    const { data, isLoading, isError } = useTeachers(open ? debouncedSearch : '', Boolean(teacherId) || open)
    const teachers = data?.items ?? []
    const named = chosen?.id === teacherId
        ? chosen
        : teachers.find(teacher => teacher.id === teacherId) ?? null

    let label = t('courses.filters.allTeachers')

    if (teacherId) {
        label = named?.displayName ?? (isLoading ? t('common.loading') : t('courses.unknownTeacher'))
    }

    const choose = (teacher: TeacherOption | null) => {
        setChosen(teacher)
        setOpen(false)
        setSearch('')
        onChange(teacher?.id ?? null)
    }

    return (
        <div ref={containerRef} className="relative space-y-1 md:w-64">
            <span id={`${id}-label`} className="block text-sm font-medium text-slate-700">{t('courses.filters.teacher')}</span>
            <button
                type="button"
                aria-haspopup="listbox"
                aria-expanded={open}
                aria-labelledby={`${id}-label ${id}-value`}
                onClick={() => setOpen(current => !current)}
                onKeyDown={event => {
                    if (event.key === 'Escape') {
                        setOpen(false)
                    }
                }}
                className="flex w-full items-center justify-between gap-2 rounded-lg border border-slate-300 bg-white px-3 py-2 text-left text-sm focus:border-blue-500 focus:ring-2 focus:ring-blue-200 focus:outline-none"
            >
                <span id={`${id}-value`} className="truncate">{label}</span>
                <ChevronDown aria-hidden="true" className="size-4 shrink-0 text-slate-400" />
            </button>

            {open && (
                <div
                    className="absolute z-20 mt-1 w-full rounded-lg border border-slate-200 bg-white p-2 shadow-lg"
                    onKeyDown={event => {
                        if (event.key === 'Escape') {
                            setOpen(false)
                        }
                    }}
                >
                    <input
                        type="search"
                        autoFocus
                        value={search}
                        onChange={event => setSearch(event.target.value)}
                        aria-label={t('courses.filters.teacherSearch')}
                        placeholder={t('courses.filters.teacherSearch')}
                        className="mb-2 block w-full rounded-md border border-slate-300 px-3 py-1.5 text-sm focus:border-blue-500 focus:ring-2 focus:ring-blue-200 focus:outline-none"
                    />

                    <ul role="listbox" aria-labelledby={`${id}-label`} className="max-h-56 overflow-y-auto">
                        <li role="option" aria-selected={teacherId === null}>
                            <button
                                type="button"
                                onClick={() => choose(null)}
                                className="w-full rounded px-3 py-2 text-left text-sm text-slate-700 hover:bg-slate-50"
                            >
                                {t('courses.filters.allTeachers')}
                            </button>
                        </li>

                        {teachers.map(teacher => (
                            <li key={teacher.id} role="option" aria-selected={teacher.id === teacherId}>
                                <button
                                    type="button"
                                    onClick={() => choose(teacher)}
                                    className={`w-full rounded px-3 py-2 text-left text-sm hover:bg-slate-50 ${teacher.id === teacherId ? 'bg-blue-50 font-medium text-blue-800' : 'text-slate-700'}`}
                                >
                                    {teacher.displayName}
                                </button>
                            </li>
                        ))}
                    </ul>

                    {isLoading && <p className="px-3 py-2 text-sm text-slate-500">{t('common.loading')}</p>}
                    {isError && <p className="px-3 py-2 text-sm text-red-600">{t('courses.form.teacherLoadError')}</p>}
                    {!isLoading && !isError && teachers.length === 0 && (
                        <p className="px-3 py-2 text-sm text-slate-500">{t('courses.form.teacherNoResults')}</p>
                    )}
                </div>
            )}
        </div>
    )
}
