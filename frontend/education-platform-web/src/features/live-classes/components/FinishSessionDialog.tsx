import { useEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'

import { useFinishSession, type FinishOutcome } from '../hooks/use-finish-session'

export interface FinishSessionDialogTarget {
    courseId: string
    sessionId: string
    courseTitle: string
    sessionTitle: string
}

interface FinishSessionDialogProps {
    target: FinishSessionDialogTarget | null
    onClose: () => void
    /** Called after the dialog closes on success or "already ended". */
    onDone?: (outcome: Exclude<FinishOutcome, 'failed'>) => void
}

/**
 * The warning before Finish (016 contracts/admin-ui.md "Finish dialog"). "Cancel" is focused first and
 * "Finish session" is disabled while the request runs.
 */
export function FinishSessionDialog({ target, onClose, onDone }: FinishSessionDialogProps) {
    const { t } = useTranslation()
    const dialogRef = useRef<HTMLDialogElement>(null)
    const cancelRef = useRef<HTMLButtonElement>(null)
    const { finish, isPending } = useFinishSession()
    const [errorKey, setErrorKey] = useState<string | null>(null)
    const open = target !== null

    useEffect(() => {
        const dialog = dialogRef.current

        if (!dialog) {
            return
        }

        if (open && !dialog.open) {
            // jsdom has no showModal; fall back to the open attribute there.
            if (typeof dialog.showModal === 'function') {
                dialog.showModal()
            } else {
                dialog.setAttribute('open', '')
            }

            cancelRef.current?.focus()
        } else if (!open && dialog.open) {
            if (typeof dialog.close === 'function') {
                dialog.close()
            } else {
                dialog.removeAttribute('open')
            }
        }
    }, [open])

    const close = () => {
        setErrorKey(null)
        onClose()
    }

    const confirm = async () => {
        if (!target || isPending) {
            return
        }

        setErrorKey(null)
        const { outcome, messageKey } = await finish(target)

        if (outcome === 'failed') {
            setErrorKey(messageKey ?? 'common.unexpectedError')
            return
        }

        close()
        onDone?.(outcome)
    }

    return (
        <dialog
            ref={dialogRef}
            aria-labelledby="finish-session-title"
            aria-describedby="finish-session-body"
            onCancel={event => {
                event.preventDefault()

                if (!isPending) {
                    close()
                }
            }}
            className="m-auto w-[calc(100%-2rem)] max-w-md rounded-xl p-0 shadow-xl backdrop:bg-slate-900/40"
        >
            {target && (
                <div className="space-y-4 p-6">
                    <h2 id="finish-session-title" className="text-lg font-semibold text-slate-900">
                        {t('liveClasses.finishDialog.title')}
                    </h2>

                    <p id="finish-session-body" className="text-sm text-slate-600">
                        {t('liveClasses.finishDialog.body', {
                            session: target.sessionTitle,
                            course: target.courseTitle,
                        })}
                    </p>

                    {errorKey && (
                        <p role="alert" className="rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700">
                            {t(errorKey)}
                        </p>
                    )}

                    <div className="flex flex-col-reverse gap-2 pt-2 sm:flex-row sm:justify-end">
                        <button
                            ref={cancelRef}
                            type="button"
                            onClick={close}
                            disabled={isPending}
                            className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:opacity-50"
                        >
                            {t('common.cancel')}
                        </button>

                        <button
                            type="button"
                            onClick={() => void confirm()}
                            disabled={isPending}
                            className="rounded-lg bg-red-600 px-4 py-2 text-sm font-medium text-white hover:bg-red-700 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-red-600 disabled:cursor-not-allowed disabled:opacity-50"
                        >
                            {isPending ? t('liveClasses.finishDialog.finishing') : t('liveClasses.finishDialog.confirm')}
                        </button>
                    </div>
                </div>
            )}
        </dialog>
    )
}
