import { useId, useRef, useState, type FormEvent, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'

import { CharacterCounter } from '../../../components/ui/CharacterCounter'

interface QuestionTextFormProps {
    label: string
    sendLabel: string
    limit: number
    rows: number
    /** What is in the box at first. */
    initialText?: string
    autoFocus?: boolean
    /** A translated error; it is announced and linked to the box. */
    error: string | null
    /** Shown under the box and read with it. */
    note?: string
    /** More fields, under the box. */
    children?: ReactNode
    /** Checks those fields; false stops the sending. */
    onCheck?: () => boolean
    /** Sends the trimmed text; a rejected promise keeps it in the box. */
    onSend: (text: string) => Promise<unknown>
    onCancel?: () => void
}

/**
 * The box to ask or to reply in: a counter, one request at a time, and the text kept until it is sent
 * (contracts/questions-ui.md "Keyboard and screen readers").
 */
export function QuestionTextForm({
    label, sendLabel, limit, rows, initialText = '', autoFocus, error, note, children, onCheck, onSend, onCancel,
}: QuestionTextFormProps) {
    const { t } = useTranslation()
    const id = useId()
    const [text, setText] = useState(initialText)
    const [sending, setSending] = useState(false)
    // State changes only after a render, too late for the second click of a double click.
    const busy = useRef(false)
    const box = useRef<HTMLTextAreaElement>(null)

    const length = text.trim().length
    const invalid = Boolean(error) || length > limit

    const submit = async (event: FormEvent) => {
        event.preventDefault()
        if (busy.current || length === 0 || length > limit || onCheck?.() === false) {
            return
        }

        busy.current = true
        setSending(true)
        try {
            await onSend(text.trim())
            setText('')
        } catch {
            // `error` says why.
        } finally {
            busy.current = false
            setSending(false)
            box.current?.focus()
        }
    }

    const describedBy = [`${id}-counter`, note && `${id}-note`, error && `${id}-error`].filter(Boolean).join(' ')

    return (
        <form noValidate onSubmit={submit} aria-busy={sending} className="space-y-3">
            <div className="space-y-2">
                <label htmlFor={id} className="text-sm font-medium text-slate-700">{label}</label>
                <textarea
                    ref={box}
                    id={id}
                    rows={rows}
                    autoFocus={autoFocus}
                    value={text}
                    // Not disabled: that would take the focus out of the box.
                    readOnly={sending}
                    onChange={event => setText(event.target.value)}
                    aria-invalid={invalid}
                    aria-describedby={describedBy}
                    className="block w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900 focus:border-blue-500 focus:ring-2 focus:ring-blue-200 focus:outline-none aria-invalid:border-red-400"
                />
                <div className="flex justify-end">
                    <CharacterCounter id={`${id}-counter`} length={length} limit={limit} />
                </div>
            </div>

            {children}

            {note && <p id={`${id}-note`} className="text-xs text-slate-500">{note}</p>}

            {error && (
                <p id={`${id}-error`} role="alert" className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
                    {error}
                </p>
            )}

            <div className="flex flex-col-reverse gap-2 sm:flex-row sm:justify-end">
                {onCancel && (
                    <button
                        type="button"
                        onClick={onCancel}
                        disabled={sending}
                        className="rounded-lg border border-slate-300 bg-white px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:opacity-50"
                    >
                        {t('common.cancel')}
                    </button>
                )}
                <button
                    type="submit"
                    disabled={sending || length === 0 || length > limit}
                    className="rounded-lg bg-blue-600 px-4 py-2 text-sm font-medium text-white hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50"
                >
                    {sending ? t('questions.sending') : sendLabel}
                </button>
            </div>
        </form>
    )
}
