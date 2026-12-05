import { useEffect, useId, useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Info } from 'lucide-react'

import { CharacterCounter } from '../../../components/ui/CharacterCounter'
import { MarkdownEditor } from '../../../components/ui/MarkdownEditor'
import { toUtcIso } from '../../../lib/date-time'
import {
    SESSION_DESCRIPTION_MAX_LENGTH,
    SESSION_TITLE_MAX_LENGTH,
    validateSessionForm,
    type SessionFormValues,
} from '../session-validation'
import type { CreateSessionRequest } from '../types'
import { SessionTimeFields } from './SessionTimeFields'

interface SessionFormProps {
    mode: 'plan' | 'edit'
    initialTitle?: string
    initialDescription?: string
    pending: boolean
    serverError?: string | null
    onSubmit: (request: CreateSessionRequest) => void
    onCancel: () => void
    onDirtyChange?: (dirty: boolean) => void
}

/**
 * Plans a session (title, Markdown description, local start and end) or edits a planned session's
 * title and description (007 US4, data-model.md SessionFormValues).
 */
export function SessionForm({
    mode,
    initialTitle = '',
    initialDescription = '',
    pending,
    serverError,
    onSubmit,
    onCancel,
    onDirtyChange,
}: SessionFormProps) {
    const { t } = useTranslation()
    const id = useId()
    const [values, setValues] = useState<SessionFormValues>({
        title: initialTitle,
        description: initialDescription,
        startsAtLocal: '',
        endsAtLocal: '',
    })
    const [submitted, setSubmitted] = useState(false)
    const withTimes = mode === 'plan'
    const errors = validateSessionForm(values, new Date(), { withTimes })
    const dirty = values.title !== initialTitle || values.description !== initialDescription ||
        values.startsAtLocal !== '' || values.endsAtLocal !== ''

    useEffect(() => {
        onDirtyChange?.(dirty)
    }, [dirty, onDirtyChange])

    const error = (key?: string) => (submitted && key
        ? t(key, { max: key.includes('title') ? SESSION_TITLE_MAX_LENGTH : SESSION_DESCRIPTION_MAX_LENGTH })
        : null)

    const submit = (event: FormEvent) => {
        event.preventDefault()
        setSubmitted(true)

        if (Object.keys(errors).length > 0) {
            return
        }

        onSubmit({
            title: values.title.trim(),
            description: values.description.trim() ? values.description : null,
            startsAt: toUtcIso(values.startsAtLocal),
            endsAt: toUtcIso(values.endsAtLocal),
        })
    }

    return (
        <form noValidate onSubmit={submit} className="space-y-5 rounded-xl border border-slate-200 bg-slate-50 p-5">
            <h3 className="text-base font-semibold text-slate-900">
                {t(mode === 'plan' ? 'sessions.form.planTitle' : 'sessions.form.editTitle')}
            </h3>

            <div className="space-y-2">
                <label htmlFor={`${id}-title`} className="text-sm font-medium text-slate-700">
                    {t('sessions.form.title')}
                </label>
                <input
                    id={`${id}-title`}
                    value={values.title}
                    onChange={event => setValues(current => ({ ...current, title: event.target.value }))}
                    aria-invalid={Boolean(error(errors.title))}
                    className="block w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900 focus:border-blue-500 focus:ring-2 focus:ring-blue-200 focus:outline-none aria-invalid:border-red-400"
                />
                <div className="flex justify-end">
                    <CharacterCounter length={values.title.trim().length} limit={SESSION_TITLE_MAX_LENGTH} />
                </div>
                {error(errors.title) && <p className="text-sm text-red-600">{error(errors.title)}</p>}
            </div>

            <MarkdownEditor
                label={t('sessions.form.description')}
                value={values.description}
                onChange={description => setValues(current => ({ ...current, description }))}
                limit={SESSION_DESCRIPTION_MAX_LENGTH}
                rows={5}
                error={error(errors.description)}
            />

            {withTimes && (
                <>
                    <SessionTimeFields
                        startsAtLocal={values.startsAtLocal}
                        endsAtLocal={values.endsAtLocal}
                        onChange={(startsAtLocal, endsAtLocal) =>
                            setValues(current => ({ ...current, startsAtLocal, endsAtLocal }))}
                        startError={submitted && errors.startsAtLocal ? t(errors.startsAtLocal) : null}
                        endError={submitted && errors.endsAtLocal ? t(errors.endsAtLocal) : null}
                    />

                    {/* 003 FR-015 */}
                    <p className="flex items-start gap-2 text-sm text-slate-600">
                        <Info aria-hidden="true" className="mt-0.5 size-4 shrink-0 text-blue-600" />
                        {t('sessions.form.notifyNote')}
                    </p>
                </>
            )}

            {serverError && (
                <p role="alert" className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
                    {serverError}
                </p>
            )}

            <div className="flex flex-col-reverse gap-2 sm:flex-row sm:justify-end">
                <button
                    type="button"
                    onClick={onCancel}
                    disabled={pending}
                    className="rounded-lg border border-slate-300 bg-white px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:opacity-50"
                >
                    {t('common.cancel')}
                </button>
                <button
                    type="submit"
                    disabled={pending}
                    className="rounded-lg bg-blue-600 px-4 py-2 text-sm font-medium text-white hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50"
                >
                    {pending ? t('common.saving') : t(mode === 'plan' ? 'sessions.form.planSubmit' : 'common.save')}
                </button>
            </div>
        </form>
    )
}
