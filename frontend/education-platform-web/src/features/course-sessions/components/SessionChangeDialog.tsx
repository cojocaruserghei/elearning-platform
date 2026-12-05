import { useId, useState } from 'react'
import { useTranslation } from 'react-i18next'

import { CharacterCounter } from '../../../components/ui/CharacterCounter'
import { ConfirmDialog } from '../../../components/ui/ConfirmDialog'
import { toLocalInputValue, toUtcIso } from '../../../lib/date-time'
import { CHANGE_REASON_MAX_LENGTH, validateChangeReason, validateTimes } from '../session-validation'
import type { CourseSession } from '../types'
import { SessionTimeFields } from './SessionTimeFields'

interface SessionChangeDialogProps {
    kind: 'reschedule' | 'cancel'
    session: CourseSession
    pending: boolean
    /** A translated server error. */
    error?: string | null
    onConfirm: (change: { reason: string; startsAt?: string; endsAt?: string }) => void
    onCancel: () => void
}

/**
 * Reschedule and cancel, both with the required reason (007 US4 scenario 2, data-model.md
 * ChangeReason.reason). Reschedule also asks for the new local start and end.
 */
export function SessionChangeDialog({ kind, session, pending, error, onConfirm, onCancel }: SessionChangeDialogProps) {
    const { t } = useTranslation()
    const id = useId()
    const [reason, setReason] = useState('')
    const [startsAtLocal, setStartsAtLocal] = useState(toLocalInputValue(session.startsAt))
    const [endsAtLocal, setEndsAtLocal] = useState(toLocalInputValue(session.endsAt))
    const [submitted, setSubmitted] = useState(false)

    const reasonError = validateChangeReason(reason)
    const timeErrors = kind === 'reschedule' ? validateTimes(startsAtLocal, endsAtLocal, new Date()) : {}
    const invalid = Boolean(reasonError) || Object.keys(timeErrors).length > 0

    return (
        <ConfirmDialog
            open
            destructive={kind === 'cancel'}
            title={t(`sessions.${kind}.title`)}
            message={t(`sessions.${kind}.message`, { title: session.title })}
            confirmLabel={t(`sessions.${kind}.confirm`)}
            pending={pending}
            error={error}
            onCancel={onCancel}
            onConfirm={() => {
                setSubmitted(true)

                if (invalid) {
                    return
                }

                onConfirm(kind === 'reschedule'
                    ? { reason: reason.trim(), startsAt: toUtcIso(startsAtLocal), endsAt: toUtcIso(endsAtLocal) }
                    : { reason: reason.trim() })
            }}
        >
            {kind === 'reschedule' && (
                <SessionTimeFields
                    startsAtLocal={startsAtLocal}
                    endsAtLocal={endsAtLocal}
                    onChange={(start, end) => {
                        setStartsAtLocal(start)
                        setEndsAtLocal(end)
                    }}
                    startError={submitted && timeErrors.startsAtLocal ? t(timeErrors.startsAtLocal) : null}
                    endError={submitted && timeErrors.endsAtLocal ? t(timeErrors.endsAtLocal) : null}
                />
            )}

            <div className="space-y-1">
                <label htmlFor={`${id}-reason`} className="text-sm font-medium text-slate-700">
                    {t('sessions.reason.label')}
                </label>
                <textarea
                    id={`${id}-reason`}
                    value={reason}
                    onChange={event => setReason(event.target.value)}
                    rows={3}
                    required
                    aria-invalid={submitted && Boolean(reasonError)}
                    className="block w-full rounded-lg border border-slate-300 px-3 py-2 text-sm text-slate-900 focus:border-blue-500 focus:ring-2 focus:ring-blue-200 focus:outline-none aria-invalid:border-red-400"
                />
                <div className="flex items-start justify-between gap-3">
                    <p className="text-xs text-slate-500">{t('sessions.reason.hint')}</p>
                    <CharacterCounter length={reason.trim().length} limit={CHANGE_REASON_MAX_LENGTH} />
                </div>
                {submitted && reasonError && (
                    <p className="text-sm text-red-600">{t(reasonError, { max: CHANGE_REASON_MAX_LENGTH })}</p>
                )}
            </div>
        </ConfirmDialog>
    )
}
