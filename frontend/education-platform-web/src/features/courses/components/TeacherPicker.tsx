import { useEffect, useId, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Check, Search } from 'lucide-react'

import { useTeachers } from '../../users/hooks/use-teachers'
import type { TeacherOption } from '../../users/types'

const SEARCH_DELAY_MS = 300

interface TeacherPickerProps {
    value: TeacherOption | null
    onChange: (teacher: TeacherOption | null) => void
    error?: string | null
    disabled?: boolean
    /** 027: the course's current teacher, shown as current and not selectable. */
    excludeId?: string
}

/**
 * The Admin's required teacher choice when creating a course (007 FR-010, research R15). It searches
 * active teachers 300 ms after the last keystroke and shows up to 20 matches.
 */
export function TeacherPicker({ value, onChange, error, disabled = false, excludeId }: TeacherPickerProps) {
    const { t } = useTranslation()
    const id = useId()
    const [search, setSearch] = useState('')
    const [debouncedSearch, setDebouncedSearch] = useState('')

    useEffect(() => {
        const timer = window.setTimeout(() => setDebouncedSearch(search), SEARCH_DELAY_MS)
        return () => window.clearTimeout(timer)
    }, [search])

    const { data, isLoading, isError } = useTeachers(debouncedSearch, !disabled)
    const teachers = data?.items ?? []

    return (
        <fieldset className="space-y-2" aria-describedby={error ? `${id}-error` : undefined}>
            <legend className="text-sm font-medium text-slate-700">{t('courses.form.teacher')}</legend>

            <p className="text-sm text-slate-600">
                {value
                    ? t('courses.form.teacherSelected', { name: value.displayName })
                    : t('courses.form.teacherNoneSelected')}
            </p>

            <div className="relative">
                <Search aria-hidden="true" className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-slate-400" />
                <input
                    type="search"
                    value={search}
                    onChange={event => setSearch(event.target.value)}
                    disabled={disabled}
                    aria-label={t('courses.form.teacherSearch')}
                    placeholder={t('courses.form.teacherSearch')}
                    className="block w-full rounded-lg border border-slate-300 py-2 pr-3 pl-9 text-sm focus:border-blue-500 focus:ring-2 focus:ring-blue-200 focus:outline-none"
                />
            </div>

            <div className="max-h-56 overflow-y-auto rounded-lg border border-slate-200" aria-busy={isLoading}>
                {isLoading && <p className="p-3 text-sm text-slate-500">{t('common.loading')}</p>}
                {isError && <p className="p-3 text-sm text-red-600">{t('courses.form.teacherLoadError')}</p>}
                {!isLoading && !isError && teachers.length === 0 && (
                    <p className="p-3 text-sm text-slate-500">{t('courses.form.teacherNoResults')}</p>
                )}
                {!isLoading && !isError && excludeId !== undefined && !debouncedSearch &&
                    teachers.length > 0 && teachers.every(teacher => teacher.id === excludeId) && (
                    <p className="p-3 text-sm text-slate-500">{t('courses.teacher.noOtherTeachers')}</p>
                )}

                <ul className="divide-y divide-slate-100">
                    {teachers.map(teacher => {
                        const selected = value?.id === teacher.id
                        const current = teacher.id === excludeId

                        return (
                            <li key={teacher.id}>
                                <button
                                    type="button"
                                    aria-pressed={selected}
                                    disabled={disabled || current}
                                    onClick={() => onChange(selected ? null : teacher)}
                                    className={`flex w-full items-center justify-between px-3 py-2 text-left text-sm hover:bg-slate-50 disabled:cursor-default disabled:hover:bg-transparent ${selected ? 'bg-blue-50 font-medium text-blue-800' : 'text-slate-700'}`}
                                >
                                    <span>
                                        {teacher.displayName}
                                        {current && (
                                            <span className="ml-2 text-xs text-slate-500">{t('courses.teacher.current')}</span>
                                        )}
                                    </span>
                                    {selected && <Check aria-hidden="true" className="size-4" />}
                                </button>
                            </li>
                        )
                    })}
                </ul>
            </div>

            {error && <p id={`${id}-error`} className="text-sm text-red-600">{error}</p>}
        </fieldset>
    )
}
