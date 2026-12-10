import { useEffect, useId, useRef, useState } from 'react'
import { createPortal } from 'react-dom'
import { useTranslation } from 'react-i18next'

import { normalizeLinkInput } from '../../../lib/markdown/safe-url'

interface LinkDialogProps {
    open: boolean
    /** The link under the cursor, when editing one. */
    initialUrl: string
    /** The selected text; when empty, the dialog asks for the text to show. */
    selectedText: string
    onSave: (href: string, text: string) => void
    onRemove: () => void
    onClose: () => void
}

/**
 * Adds, edits or removes a link (026 FR-007, research R6). Only http, https and mailto addresses are
 * accepted. The dialog is rendered outside the form it belongs to, and its submit never reaches that
 * form, so adding a link never saves the course.
 */
export function LinkDialog({ open, initialUrl, selectedText, onSave, onRemove, onClose }: LinkDialogProps) {
    const { t } = useTranslation()
    const dialogRef = useRef<HTMLDialogElement>(null)
    const [url, setUrl] = useState(initialUrl)
    const [text, setText] = useState('')
    const [invalid, setInvalid] = useState(false)
    const id = useId()
    const editing = initialUrl !== ''
    const asksText = !editing && selectedText === ''

    useEffect(() => {
        const dialog = dialogRef.current

        if (!dialog) {
            return
        }

        if (open && !dialog.open) {
            setUrl(initialUrl)
            setText('')
            setInvalid(false)

            // jsdom has no showModal; fall back to the open attribute there.
            if (typeof dialog.showModal === 'function') {
                dialog.showModal()
            } else {
                dialog.setAttribute('open', '')
            }
        } else if (!open && dialog.open) {
            dialog.close()
        }
    }, [open, initialUrl])

    const save = () => {
        const href = normalizeLinkInput(url)

        if (!href) {
            setInvalid(true)

            return
        }

        onSave(href, text.trim())
    }

    const inputClass =
        'block w-full rounded-lg border border-slate-300 px-3 py-2 text-sm text-slate-900 focus:border-blue-500 focus:ring-2 focus:ring-blue-200 focus:outline-none aria-invalid:border-red-400'

    return createPortal(
        <dialog
            ref={dialogRef}
            aria-labelledby={`${id}-title`}
            onCancel={(event) => {
                event.preventDefault()
                onClose()
            }}
            className="m-auto w-[calc(100%-2rem)] max-w-md rounded-xl p-0 shadow-xl backdrop:bg-slate-900/40"
        >
            <form
                className="space-y-4 p-6"
                onSubmit={(event) => {
                    event.preventDefault()
                    event.stopPropagation()
                    save()
                }}
            >
                <h2 id={`${id}-title`} className="text-lg font-semibold text-slate-900">
                    {t('editor.link.title')}
                </h2>

                <div className="space-y-1">
                    <label htmlFor={`${id}-url`} className="text-sm font-medium text-slate-700">
                        {t('editor.link.url')}
                    </label>
                    <input
                        id={`${id}-url`}
                        type="text"
                        inputMode="url"
                        autoComplete="off"
                        value={url}
                        autoFocus
                        onChange={(event) => {
                            setUrl(event.target.value)
                            setInvalid(false)
                        }}
                        aria-invalid={invalid}
                        aria-describedby={invalid ? `${id}-error` : undefined}
                        className={inputClass}
                    />
                    {invalid && (
                        <p id={`${id}-error`} role="alert" className="text-sm text-red-600">
                            {t('editor.link.invalid')}
                        </p>
                    )}
                </div>

                {asksText && (
                    <div className="space-y-1">
                        <label htmlFor={`${id}-text`} className="text-sm font-medium text-slate-700">
                            {t('editor.link.text')}
                        </label>
                        <input
                            id={`${id}-text`}
                            type="text"
                            value={text}
                            onChange={(event) => setText(event.target.value)}
                            className={inputClass}
                        />
                    </div>
                )}

                <div className="flex flex-col-reverse gap-2 pt-2 sm:flex-row sm:justify-end">
                    {editing && (
                        <button
                            type="button"
                            onClick={onRemove}
                            className="rounded-lg border border-red-200 px-4 py-2 text-sm font-medium text-red-700 hover:bg-red-50 sm:mr-auto"
                        >
                            {t('editor.link.remove')}
                        </button>
                    )}
                    <button
                        type="button"
                        onClick={onClose}
                        className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
                    >
                        {t('editor.cancel')}
                    </button>
                    <button
                        type="submit"
                        className="rounded-lg bg-blue-600 px-4 py-2 text-sm font-medium text-white hover:bg-blue-700 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-600"
                    >
                        {t('editor.link.save')}
                    </button>
                </div>
            </form>
        </dialog>,
        document.body,
    )
}
