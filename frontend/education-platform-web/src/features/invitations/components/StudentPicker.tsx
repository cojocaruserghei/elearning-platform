import { useId, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Check, Search, X } from 'lucide-react'

import { MIN_STUDENT_SEARCH_LENGTH, useStudentSearch } from '../hooks/use-student-search'
import type { StudentOption } from '../types'
import { initials } from './initials'

interface StudentPickerProps {
    value: StudentOption[]
    onChange: (students: StudentOption[]) => void
    disabled?: boolean
}

function Avatar({ name }: { name: string }) {
    return (
        <span aria-hidden="true" className="flex size-7 shrink-0 items-center justify-center rounded-full bg-indigo-100 text-xs font-semibold text-indigo-800">
            {initials(name)}
        </span>
    )
}

/**
 * Picks registered students by name for the invite dialog (008 US1, FR-014). It shows display names
 * and avatar initials, never an email.
 */
export function StudentPicker({ value, onChange, disabled = false }: StudentPickerProps) {
    const { t } = useTranslation()
    const id = useId()
    const [search, setSearch] = useState('')
    const { data, isFetching, isError, enabled } = useStudentSearch(search)
    const students = enabled ? data?.items ?? [] : []
    const selectedIds = new Set(value.map(student => student.id))

    const toggle = (student: StudentOption) => onChange(selectedIds.has(student.id)
        ? value.filter(selected => selected.id !== student.id)
        : [...value, student])

    return (
        <fieldset className="space-y-2" disabled={disabled}>
            <legend className="text-sm font-medium text-slate-700">{t('invitations.picker.label')}</legend>

            {value.length > 0 && (
                <ul className="flex flex-wrap gap-2" aria-label={t('invitations.picker.selected')}>
                    {value.map(student => (
                        <li key={student.id} className="inline-flex items-center gap-1.5 rounded-full bg-indigo-50 py-1 pr-1 pl-1 text-sm text-indigo-900">
                            <Avatar name={student.displayName} />
                            {student.displayName}
                            <button
                                type="button"
                                onClick={() => toggle(student)}
                                className="rounded-full p-1 hover:bg-indigo-100"
                                aria-label={t('invitations.picker.remove', { name: student.displayName })}
                            >
                                <X aria-hidden="true" className="size-3.5" />
                            </button>
                        </li>
                    ))}
                </ul>
            )}

            <div className="relative">
                <Search aria-hidden="true" className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-slate-400" />
                <input
                    id={`${id}-search`}
                    type="search"
                    value={search}
                    onChange={event => setSearch(event.target.value)}
                    aria-label={t('invitations.picker.search')}
                    placeholder={t('invitations.picker.search')}
                    className="block w-full rounded-lg border border-slate-300 py-2 pr-3 pl-9 text-sm focus:border-indigo-500 focus:ring-2 focus:ring-indigo-200 focus:outline-none"
                />
            </div>

            <div className="max-h-48 overflow-y-auto rounded-lg border border-slate-200" aria-busy={isFetching} aria-live="polite">
                {!enabled && (
                    <p className="p-3 text-sm text-slate-500">
                        {t('invitations.picker.minLength', { count: MIN_STUDENT_SEARCH_LENGTH })}
                    </p>
                )}
                {enabled && isError && <p className="p-3 text-sm text-red-600">{t('invitations.picker.loadError')}</p>}
                {enabled && !isError && !isFetching && students.length === 0 && (
                    <p className="p-3 text-sm text-slate-500">{t('invitations.picker.noResults')}</p>
                )}

                <ul className="divide-y divide-slate-100">
                    {students.map(student => {
                        const selected = selectedIds.has(student.id)

                        return (
                            <li key={student.id}>
                                <button
                                    type="button"
                                    aria-pressed={selected}
                                    onClick={() => toggle(student)}
                                    className={`flex w-full items-center gap-3 px-3 py-2 text-left text-sm hover:bg-slate-50 ${selected ? 'bg-indigo-50 font-medium text-indigo-800' : 'text-slate-700'}`}
                                >
                                    <Avatar name={student.displayName} />
                                    <span className="flex-1">{student.displayName}</span>
                                    {selected && <Check aria-hidden="true" className="size-4" />}
                                </button>
                            </li>
                        )
                    })}
                </ul>
            </div>
        </fieldset>
    )
}
