import { useId, useState } from 'react'
import { useTranslation } from 'react-i18next'

import { CharacterCounter } from './CharacterCounter'
import { MarkdownContent } from './MarkdownContent'

interface MarkdownEditorProps {
    label: string
    value: string
    onChange: (value: string) => void
    limit: number
    error?: string | null
    disabled?: boolean
    rows?: number
}

/**
 * A plain Markdown textarea with a preview (007 FR-003, research R4). The counter counts the source
 * exactly as typed, because that is what the API limits.
 */
export function MarkdownEditor({
    label,
    value,
    onChange,
    limit,
    error,
    disabled = false,
    rows = 8,
}: MarkdownEditorProps) {
    const { t } = useTranslation()
    const [mode, setMode] = useState<'write' | 'preview'>('write')
    const id = useId()
    const counterId = `${id}-counter`
    const errorId = `${id}-error`

    const tabClass = (active: boolean) =>
        `rounded-md px-3 py-1 text-xs font-medium ${active ? 'bg-white text-slate-900 shadow-sm' : 'text-slate-600 hover:text-slate-900'}`

    return (
        <div className="space-y-2">
            <div className="flex flex-wrap items-center justify-between gap-2">
                <label htmlFor={id} className="text-sm font-medium text-slate-700">
                    {label}
                </label>

                <div className="flex rounded-lg bg-slate-100 p-1" role="group" aria-label={label}>
                    <button
                        type="button"
                        aria-pressed={mode === 'write'}
                        className={tabClass(mode === 'write')}
                        onClick={() => setMode('write')}
                    >
                        {t('editor.write')}
                    </button>
                    <button
                        type="button"
                        aria-pressed={mode === 'preview'}
                        className={tabClass(mode === 'preview')}
                        onClick={() => setMode('preview')}
                    >
                        {t('editor.preview')}
                    </button>
                </div>
            </div>

            {mode === 'write' ? (
                <textarea
                    id={id}
                    value={value}
                    onChange={event => onChange(event.target.value)}
                    rows={rows}
                    disabled={disabled}
                    aria-invalid={Boolean(error)}
                    aria-describedby={`${counterId}${error ? ` ${errorId}` : ''}`}
                    className="block w-full rounded-lg border border-slate-300 px-3 py-2 font-mono text-sm text-slate-900 focus:border-blue-500 focus:ring-2 focus:ring-blue-200 focus:outline-none aria-invalid:border-red-400 disabled:bg-slate-50"
                />
            ) : (
                <div className="min-h-32 rounded-lg border border-slate-200 bg-slate-50 px-3 py-2">
                    {value.trim()
                        ? <MarkdownContent>{value}</MarkdownContent>
                        : <p className="text-sm text-slate-400">{t('editor.nothingToPreview')}</p>}
                </div>
            )}

            <div className="flex items-start justify-between gap-3">
                <p className="text-xs text-slate-500">{t('editor.markdownHint')}</p>
                <CharacterCounter id={counterId} length={value.length} limit={limit} />
            </div>

            {error && (
                <p id={errorId} className="text-sm text-red-600">
                    {error}
                </p>
            )}
        </div>
    )
}
