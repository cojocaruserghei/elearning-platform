import { useEffect, useRef, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'

interface ConfirmDialogProps {
    open: boolean
    title: string
    message?: ReactNode
    confirmLabel: string
    destructive?: boolean
    pending?: boolean
    /** Disables the confirm button, for example while a required reason is empty. */
    confirmDisabled?: boolean
    /** A translated error to show inside the dialog. */
    error?: string | null
    onConfirm: () => void
    onCancel: () => void
    children?: ReactNode
}

/**
 * The confirmation for every status change and destructive action (007 FR-006, research R6). It uses
 * the native <dialog> with showModal(), which traps focus and closes on Escape.
 */
export function ConfirmDialog({
    open,
    title,
    message,
    confirmLabel,
    destructive = false,
    pending = false,
    confirmDisabled = false,
    error,
    onConfirm,
    onCancel,
    children,
}: ConfirmDialogProps) {
    const { t } = useTranslation()
    const dialogRef = useRef<HTMLDialogElement>(null)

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
        } else if (!open && dialog.open) {
            dialog.close()
        }
    }, [open])

    const confirmClass = destructive
        ? 'bg-red-600 hover:bg-red-700 focus-visible:outline-red-600'
        : 'bg-blue-600 hover:bg-blue-700 focus-visible:outline-blue-600'

    return (
        <dialog
            ref={dialogRef}
            aria-labelledby="confirm-dialog-title"
            onCancel={event => {
                event.preventDefault()

                if (!pending) {
                    onCancel()
                }
            }}
            className="m-auto w-[calc(100%-2rem)] max-w-md rounded-xl p-0 shadow-xl backdrop:bg-slate-900/40"
        >
            <form
                method="dialog"
                className="space-y-4 p-6"
                onSubmit={event => {
                    event.preventDefault()
                    onConfirm()
                }}
            >
                <h2 id="confirm-dialog-title" className="text-lg font-semibold text-slate-900">
                    {title}
                </h2>

                {message && <div className="text-sm text-slate-600">{message}</div>}

                {children}

                {error && (
                    <p role="alert" className="rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700">
                        {error}
                    </p>
                )}

                <div className="flex flex-col-reverse gap-2 pt-2 sm:flex-row sm:justify-end">
                    <button
                        type="button"
                        onClick={onCancel}
                        disabled={pending}
                        className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:opacity-50"
                    >
                        {t('common.cancel')}
                    </button>

                    <button
                        type="submit"
                        disabled={pending || confirmDisabled}
                        className={`rounded-lg px-4 py-2 text-sm font-medium text-white focus-visible:outline-2 focus-visible:outline-offset-2 disabled:cursor-not-allowed disabled:opacity-50 ${confirmClass}`}
                    >
                        {pending ? t('common.saving') : confirmLabel}
                    </button>
                </div>
            </form>
        </dialog>
    )
}
