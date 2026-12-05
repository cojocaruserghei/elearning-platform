import { useEffect, useId, useMemo, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'

import { getProblemMessageKey, getProblemNumber } from '../../../lib/problem-messages'
import { parseEmailList } from '../email-list'
import { useSendInvitations } from '../hooks/use-invitation-mutations'
import { MAX_RECIPIENTS, type InviteFormValues } from '../types'
import { InviteResults } from './InviteResults'
import { StudentPicker } from './StudentPicker'

interface InviteDialogProps {
    courseId: string
    onClose: () => void
}

const emptyForm: InviteFormValues = { students: [], emailsText: '' }

/**
 * The invite dialog (008 US1, US2): pick students and paste addresses, 1–50 in all, then see one
 * result per recipient. It uses the native <dialog>, like ConfirmDialog.
 */
export function InviteDialog({ courseId, onClose }: InviteDialogProps) {
    const { t } = useTranslation()
    const id = useId()
    const dialogRef = useRef<HTMLDialogElement>(null)
    const [form, setForm] = useState<InviteFormValues>(emptyForm)
    const send = useSendInvitations(courseId)

    const emails = useMemo(() => parseEmailList(form.emailsText), [form.emailsText])
    const total = form.students.length + emails.length
    const tooMany = total > MAX_RECIPIENTS
    const studentNames = useMemo(
        () => new Map(form.students.map(student => [student.id, student.displayName])),
        [form.students],
    )

    useEffect(() => {
        const dialog = dialogRef.current

        if (dialog && !dialog.open) {
            // jsdom has no showModal; fall back to the open attribute there.
            if (typeof dialog.showModal === 'function') {
                dialog.showModal()
            } else {
                dialog.setAttribute('open', '')
            }
        }
    }, [])

    const close = () => {
        if (!send.isPending) {
            onClose()
        }
    }

    const submit = () => send.mutate({ studentIds: form.students.map(student => student.id), emails })

    const errorText = send.isError
        ? t(getProblemMessageKey('sendInvitations', send.error), {
            remaining: getProblemNumber(send.error, 'remainingToday') ?? 0,
        })
        : null

    return (
        <dialog
            ref={dialogRef}
            aria-labelledby={`${id}-title`}
            onCancel={event => {
                event.preventDefault()
                close()
            }}
            className="m-auto w-[calc(100%-2rem)] max-w-xl rounded-xl p-0 shadow-xl backdrop:bg-slate-900/40"
        >
            <div className="space-y-5 p-6">
                <h2 id={`${id}-title`} className="text-lg font-semibold text-slate-900">
                    {t('invitations.dialog.title')}
                </h2>

                {send.isSuccess ? (
                    <InviteResults response={send.data} studentNames={studentNames} />
                ) : (
                    <form
                        id={`${id}-form`}
                        className="space-y-5"
                        onSubmit={event => {
                            event.preventDefault()
                            submit()
                        }}
                    >
                        <StudentPicker
                            value={form.students}
                            onChange={students => setForm(current => ({ ...current, students }))}
                            disabled={send.isPending}
                        />

                        <div className="space-y-2">
                            <label htmlFor={`${id}-emails`} className="text-sm font-medium text-slate-700">
                                {t('invitations.dialog.emailsLabel')}
                            </label>
                            <textarea
                                id={`${id}-emails`}
                                rows={4}
                                value={form.emailsText}
                                onChange={event => setForm(current => ({ ...current, emailsText: event.target.value }))}
                                disabled={send.isPending}
                                aria-describedby={`${id}-emails-hint`}
                                placeholder="ana@example.com, ion@example.com"
                                className="block w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:ring-2 focus:ring-indigo-200 focus:outline-none"
                            />
                            <p id={`${id}-emails-hint`} className="text-xs text-slate-500">
                                {t('invitations.dialog.emailsHint')}
                            </p>
                        </div>

                        <p className={`text-sm ${tooMany ? 'font-medium text-red-700' : 'text-slate-600'}`} aria-live="polite">
                            {t('invitations.dialog.count', { count: total, max: MAX_RECIPIENTS })}
                            {tooMany && ` ${t('invitations.dialog.tooMany', { max: MAX_RECIPIENTS })}`}
                        </p>

                        {errorText && (
                            <p role="alert" className="rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700">
                                {errorText}
                            </p>
                        )}
                    </form>
                )}

                <div className="flex flex-col-reverse gap-2 pt-2 sm:flex-row sm:justify-end">
                    <button
                        type="button"
                        onClick={close}
                        disabled={send.isPending}
                        className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:opacity-50"
                    >
                        {send.isSuccess ? t('invitations.dialog.done') : t('common.cancel')}
                    </button>

                    {!send.isSuccess && (
                        <button
                            type="submit"
                            form={`${id}-form`}
                            disabled={send.isPending || total === 0 || tooMany}
                            className="rounded-lg bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-700 disabled:cursor-not-allowed disabled:opacity-50"
                        >
                            {send.isPending ? t('invitations.dialog.sending') : t('invitations.dialog.send')}
                        </button>
                    )}
                </div>
            </div>
        </dialog>
    )
}
