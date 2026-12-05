import { useEffect, useId, useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'

import { CharacterCounter } from '../../../components/ui/CharacterCounter'
import { MarkdownEditor } from '../../../components/ui/MarkdownEditor'
import type { TeacherOption } from '../../users/types'
import { hasErrors, validateCourseForm } from '../course-validation'
import {
    COURSE_DESCRIPTION_MAX_LENGTH,
    COURSE_TITLE_MAX_LENGTH,
    type CourseFormValues,
} from '../types'
import { TeacherPicker } from './TeacherPicker'

interface CourseFormProps {
    initialTitle?: string
    initialDescription?: string
    /** Shows the teacher picker and requires a teacher: only for an Admin creating a course. */
    withTeacherPicker?: boolean
    submitLabel: string
    pending: boolean
    /** A translated server error; the input is kept (007 US1 scenario 5). */
    serverError?: string | null
    onSubmit: (values: CourseFormValues) => void
    onCancel?: () => void
    onDirtyChange?: (dirty: boolean) => void
}

/** The create form and the Details tab's edit form (007 US1, US2, FR-004). */
export function CourseForm({
    initialTitle = '',
    initialDescription = '',
    withTeacherPicker = false,
    submitLabel,
    pending,
    serverError,
    onSubmit,
    onCancel,
    onDirtyChange,
}: CourseFormProps) {
    const { t } = useTranslation()
    const id = useId()
    const [title, setTitle] = useState(initialTitle)
    const [description, setDescription] = useState(initialDescription)
    const [teacher, setTeacher] = useState<TeacherOption | null>(null)
    const [submitted, setSubmitted] = useState(false)

    const values: CourseFormValues = { title, description, teacherId: teacher?.id ?? null }
    const errors = validateCourseForm(values, withTeacherPicker)
    const dirty = title !== initialTitle || description !== initialDescription || teacher !== null

    useEffect(() => {
        onDirtyChange?.(dirty)
    }, [dirty, onDirtyChange])

    // Warn before the page is closed or reloaded with unsaved changes (research R8).
    useEffect(() => {
        if (!dirty) {
            return
        }

        const warn = (event: BeforeUnloadEvent) => event.preventDefault()
        window.addEventListener('beforeunload', warn)
        return () => window.removeEventListener('beforeunload', warn)
    }, [dirty])

    const submit = (event: FormEvent) => {
        event.preventDefault()
        setSubmitted(true)

        if (!hasErrors(errors)) {
            onSubmit(values)
        }
    }

    // Errors show after the first submit; the counters show the limits before that.
    const titleError = submitted && errors.title ? t(errors.title, { max: COURSE_TITLE_MAX_LENGTH }) : null
    const descriptionError = submitted && errors.description
        ? t(errors.description, { max: COURSE_DESCRIPTION_MAX_LENGTH })
        : null

    return (
        <form noValidate onSubmit={submit} className="space-y-6">
            <div className="space-y-2">
                <label htmlFor={`${id}-title`} className="text-sm font-medium text-slate-700">
                    {t('courses.form.title')}
                </label>
                <input
                    id={`${id}-title`}
                    value={title}
                    onChange={event => setTitle(event.target.value)}
                    aria-invalid={Boolean(titleError)}
                    aria-describedby={`${id}-title-counter${titleError ? ` ${id}-title-error` : ''}`}
                    className="block w-full rounded-lg border border-slate-300 px-3 py-2 text-sm text-slate-900 focus:border-blue-500 focus:ring-2 focus:ring-blue-200 focus:outline-none aria-invalid:border-red-400"
                />
                <div className="flex justify-end">
                    <CharacterCounter id={`${id}-title-counter`} length={title.trim().length} limit={COURSE_TITLE_MAX_LENGTH} />
                </div>
                {titleError && <p id={`${id}-title-error`} className="text-sm text-red-600">{titleError}</p>}
            </div>

            <MarkdownEditor
                label={t('courses.form.description')}
                value={description}
                onChange={setDescription}
                limit={COURSE_DESCRIPTION_MAX_LENGTH}
                error={descriptionError}
            />

            {withTeacherPicker && (
                <TeacherPicker
                    value={teacher}
                    onChange={setTeacher}
                    error={submitted && errors.teacherId ? t(errors.teacherId) : null}
                />
            )}

            {serverError && (
                <p role="alert" className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
                    {serverError}
                </p>
            )}

            <div className="flex flex-col-reverse gap-2 sm:flex-row sm:justify-end">
                {onCancel && (
                    <button
                        type="button"
                        onClick={onCancel}
                        disabled={pending}
                        className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:opacity-50"
                    >
                        {t('common.cancel')}
                    </button>
                )}
                <button
                    type="submit"
                    disabled={pending}
                    className="rounded-lg bg-blue-600 px-4 py-2 text-sm font-medium text-white hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50"
                >
                    {pending ? t('common.saving') : submitLabel}
                </button>
            </div>
        </form>
    )
}
