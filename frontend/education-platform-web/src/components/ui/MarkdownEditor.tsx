import { Component, lazy, Suspense, useId, useMemo, useRef, useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'

import { findUnsupportedMarkdown } from '../../lib/markdown/markdown-support'
import { CharacterCounter } from './CharacterCounter'
import { ConfirmDialog } from './ConfirmDialog'
import type { RichMarkdownEditorApi } from './rich-markdown/RichMarkdownEditor'

// Loaded only when a form opens, so readers never download the editor (026 research R7).
const RichMarkdownEditor = lazy(() => import('./rich-markdown/RichMarkdownEditor'))

interface MarkdownEditorProps {
    label: string
    value: string
    onChange: (value: string) => void
    limit: number
    error?: string | null
    disabled?: boolean
    rows?: number
}

type EditorView = 'formatted' | 'markdown'

/** Catches a failed download of the formatted editor, so the form stays usable (026 research R7). */
class LoadBoundary extends Component<{ onError: (error: unknown) => void; children: ReactNode }, { failed: boolean }> {
    state = { failed: false }

    static getDerivedStateFromError() {
        return { failed: true }
    }

    componentDidCatch(error: unknown) {
        this.props.onError(error)
    }

    render() {
        return this.state.failed ? null : this.props.children
    }
}

/**
 * The Markdown editor of the course, session and FAQ forms (026). It edits formatted text by default
 * and Markdown on request; the value is always Markdown, and the counter counts that Markdown,
 * because that is what the API limits (007 FR-004). A text with content the formatted view can't
 * show opens as Markdown (FR-005, data-model EditorState.view, EditorState.unsupported).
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
    const id = useId()
    const labelId = `${id}-label`
    const counterId = `${id}-counter`
    const errorId = `${id}-error`
    const noteId = `${id}-note`

    const [view, setView] = useState<EditorView>(() =>
        findUnsupportedMarkdown(value).length > 0 ? 'markdown' : 'formatted',
    )
    const [editorKey, setEditorKey] = useState(0)
    const [switched, setSwitched] = useState(false)
    const [convert, setConvert] = useState(false)
    const [confirming, setConfirming] = useState(false)
    const [loadFailed, setLoadFailed] = useState(false)
    const textareaRef = useRef<HTMLTextAreaElement>(null)
    const richRef = useRef<RichMarkdownEditorApi | null>(null)

    const unsupported = useMemo(
        () => (view === 'markdown' ? findUnsupportedMarkdown(value) : []),
        [view, value],
    )
    const note = loadFailed ? t('editor.loadFailed') : unsupported.length > 0 ? t('editor.unsupportedNote') : null
    const describedBy = [note ? noteId : null, counterId, error ? errorId : null].filter(Boolean).join(' ')

    const showFormatted = (convertContent: boolean) => {
        setConvert(convertContent)
        setSwitched(true)
        setEditorKey((key) => key + 1)
        setView('formatted')
    }

    const switchTo = (next: EditorView) => {
        if (next === view) {
            return
        }

        if (next === 'markdown') {
            setSwitched(true)
            setView('markdown')
            requestAnimationFrame(() => textareaRef.current?.focus())

            return
        }

        if (findUnsupportedMarkdown(value).length > 0) {
            setConfirming(true)

            return
        }

        showFormatted(false)
    }

    const failLoading = () => {
        setLoadFailed(true)
        setView('markdown')
    }

    const tabClass = (active: boolean) =>
        `rounded-md px-3 py-1 text-xs font-medium ${active ? 'bg-white text-slate-900 shadow-sm' : 'text-slate-600 hover:text-slate-900'}`

    const textarea = (fallback: boolean) => (
        <textarea
            ref={fallback ? undefined : textareaRef}
            id={fallback ? undefined : id}
            value={value}
            onChange={(event) => onChange(event.target.value)}
            rows={rows}
            disabled={disabled || fallback}
            aria-labelledby={labelId}
            aria-invalid={Boolean(error)}
            aria-describedby={describedBy}
            className="block w-full rounded-lg border border-slate-300 px-3 py-2 font-mono text-sm text-slate-900 focus:border-blue-500 focus:ring-2 focus:ring-blue-200 focus:outline-none aria-invalid:border-red-400 disabled:bg-slate-50"
        />
    )

    return (
        <div className="space-y-2">
            <div className="flex flex-wrap items-center justify-between gap-2">
                <label
                    id={labelId}
                    htmlFor={view === 'markdown' ? id : undefined}
                    onClick={() => {
                        if (view === 'formatted') {
                            richRef.current?.focus()
                        }
                    }}
                    className="text-sm font-medium text-slate-700"
                >
                    {label}
                </label>

                {!loadFailed && (
                    <div className="flex rounded-lg bg-slate-100 p-1" role="group" aria-label={label}>
                        <button
                            type="button"
                            aria-pressed={view === 'formatted'}
                            disabled={disabled}
                            className={tabClass(view === 'formatted')}
                            onClick={() => switchTo('formatted')}
                        >
                            {t('editor.formatted')}
                        </button>
                        <button
                            type="button"
                            aria-pressed={view === 'markdown'}
                            disabled={disabled}
                            className={tabClass(view === 'markdown')}
                            onClick={() => switchTo('markdown')}
                        >
                            {t('editor.markdown')}
                        </button>
                    </div>
                )}
            </div>

            {note && (
                <p id={noteId} className="rounded-lg bg-amber-50 px-3 py-2 text-sm text-amber-800">
                    {note}
                </p>
            )}

            {view === 'formatted' ? (
                <LoadBoundary key={editorKey} onError={failLoading}>
                    <Suspense fallback={textarea(true)}>
                        <RichMarkdownEditor
                            value={value}
                            onChange={onChange}
                            disabled={disabled}
                            rows={rows}
                            editorId={id}
                            labelId={labelId}
                            describedBy={describedBy}
                            invalid={Boolean(error)}
                            convert={convert}
                            autoFocus={switched}
                            onReady={(api) => {
                                richRef.current = api
                            }}
                            onLoadError={failLoading}
                        />
                    </Suspense>
                </LoadBoundary>
            ) : (
                textarea(false)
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

            {/* Its submit must not reach the form this editor is in. */}
            <div onSubmit={(event) => event.stopPropagation()}>
                <ConfirmDialog
                    open={confirming}
                    title={t('editor.formatted')}
                    message={t('editor.convertWarning')}
                    confirmLabel={t('editor.continue')}
                    onConfirm={() => {
                        setConfirming(false)
                        showFormatted(true)
                    }}
                    onCancel={() => {
                        setConfirming(false)
                        textareaRef.current?.focus()
                    }}
                />
            </div>
        </div>
    )
}
