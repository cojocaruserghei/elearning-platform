import { useEffect, useLayoutEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'

import { reportedValue } from '../../../lib/markdown/reported-value'
import { LinkDialog } from './LinkDialog'
import { MarkdownToolbar } from './MarkdownToolbar'
import {
    createMarkdownEditor,
    noActiveFormats,
    type ActiveFormats,
    type MarkdownEditorHandle,
} from './markdown-editor-core'

export interface RichMarkdownEditorApi {
    focus: () => void
}

export interface RichMarkdownEditorProps {
    /** The text when the editor opens; later changes from the form replace the whole text. */
    value: string
    onChange: (value: string) => void
    disabled: boolean
    rows: number
    editorId: string
    labelId: string
    describedBy: string
    invalid: boolean
    /** Report the editor's Markdown at once, after the user agreed to convert unsupported content. */
    convert?: boolean
    autoFocus?: boolean
    onReady?: (api: RichMarkdownEditorApi) => void
    onLoadError?: (error: unknown) => void
}

// Matches MarkdownContent, so the editor looks like the page (026 FR-003).
const contentClass = [
    '[&_h1]:mt-6 [&_h1]:text-xl [&_h1]:font-semibold [&_h1]:text-slate-900',
    '[&_h2]:mt-6 [&_h2]:text-lg [&_h2]:font-semibold [&_h2]:text-slate-900',
    '[&_h3]:mt-5 [&_h3]:text-base [&_h3]:font-semibold [&_h3]:text-slate-900',
    '[&_h4]:mt-4 [&_h4]:font-semibold [&_h5]:mt-4 [&_h5]:font-semibold [&_h6]:mt-4 [&_h6]:font-semibold',
    '[&_p]:mt-3 [&_p]:leading-relaxed [&_li_p]:mt-0 [&_li]:mt-1 [&_li_ul]:mt-1 [&_li_ol]:mt-1',
    '[&_ul]:mt-3 [&_ul]:list-disc [&_ul]:pl-6 [&_ol]:mt-3 [&_ol]:list-decimal [&_ol]:pl-6',
    '[&_blockquote]:mt-3 [&_blockquote]:border-l-4 [&_blockquote]:border-slate-200 [&_blockquote]:pl-4 [&_blockquote]:text-slate-600',
    '[&_code]:rounded [&_code]:bg-slate-100 [&_code]:px-1 [&_code]:py-0.5 [&_code]:font-mono [&_code]:text-[0.9em] [&_code]:text-slate-800',
    '[&_a]:font-medium [&_a]:text-indigo-600 [&_a]:underline',
    '[&_.ProseMirror>*:first-child]:mt-0',
    '[&_.rich-markdown-empty]:before:pointer-events-none [&_.rich-markdown-empty]:before:float-left [&_.rich-markdown-empty]:before:h-0',
    '[&_.rich-markdown-empty]:before:text-slate-400 [&_.rich-markdown-empty]:before:content-[attr(data-placeholder)]',
].join(' ')

/**
 * The formatted view of the Markdown editor (026 US1, research R1, R4, R7): a toolbar, the editing
 * area and the link dialog. It reports the original text while the content is unchanged, so opening
 * and saving a form never rewrites stored text (data-model EditorState.reportedValue).
 */
export default function RichMarkdownEditor({
    value,
    onChange,
    disabled,
    rows,
    editorId,
    labelId,
    describedBy,
    invalid,
    convert = false,
    autoFocus = false,
    onReady,
    onLoadError,
}: RichMarkdownEditorProps) {
    const { t } = useTranslation()
    const rootRef = useRef<HTMLDivElement>(null)
    const handleRef = useRef<MarkdownEditorHandle | null>(null)
    const originalRef = useRef(value)
    const baselineRef = useRef('')
    const lastReportedRef = useRef(value)
    const quietRef = useRef(false)
    const onChangeRef = useRef(onChange)
    const [formats, setFormats] = useState<ActiveFormats>(noActiveFormats)
    const [link, setLink] = useState<{ url: string; text: string } | null>(null)
    const [ready, setReady] = useState(false)

    const report = (markdown: string) => {
        if (quietRef.current) {
            return
        }

        const next = reportedValue(originalRef.current, baselineRef.current, markdown)

        if (next !== lastReportedRef.current) {
            lastReportedRef.current = next
            onChangeRef.current(next)
        }
    }

    const formatsRef = useRef(formats)

    const openLink = () => {
        const handle = handleRef.current

        if (!handle) {
            return
        }

        setLink({ url: formatsRef.current.link?.href ?? '', text: handle.selectedText() })
    }

    const openLinkRef = useRef(openLink)

    // The editor calls these from its own events; keep them current without recreating it.
    useLayoutEffect(() => {
        onChangeRef.current = onChange
        formatsRef.current = formats
        openLinkRef.current = openLink
    })

    // Created once; the parent remounts this component (a new key) to load a different text.
    useEffect(() => {
        const root = rootRef.current

        if (!root) {
            return
        }

        let cancelled = false
        let created: MarkdownEditorHandle | null = null

        createMarkdownEditor({
            root,
            value: originalRef.current,
            editable: !disabled,
            placeholder: t('editor.placeholder'),
            attributes: {
                id: editorId,
                role: 'textbox',
                'aria-multiline': 'true',
                'aria-labelledby': labelId,
                'aria-describedby': describedBy,
                'aria-invalid': String(invalid),
                class: 'px-3 py-2 text-sm text-slate-700 whitespace-pre-wrap break-words outline-none',
                style: `min-height: ${Math.max(rows, 3) * 1.5}rem`,
            },
            onMarkdown: (markdown) => report(markdown),
            onFormats: setFormats,
            onLinkRequest: () => openLinkRef.current(),
        })
            .then((handle) => {
                created = handle

                if (cancelled) {
                    void handle.destroy()

                    return
                }

                handleRef.current = handle
                baselineRef.current = handle.getMarkdown()

                if (convert) {
                    // The user agreed to turn unsupported content into text (026 US2 scenario 4).
                    originalRef.current = baselineRef.current
                    lastReportedRef.current = baselineRef.current
                    onChangeRef.current(baselineRef.current)
                }

                setReady(true)
                onReady?.({ focus: () => handle.focus() })

                if (autoFocus) {
                    handle.focus()
                }
            })
            .catch((error: unknown) => {
                if (!cancelled) {
                    onLoadError?.(error)
                }
            })

        return () => {
            cancelled = true
            handleRef.current = null

            if (created) {
                void created.destroy()
            }
        }
        // Mount only: the options are read once, later changes are applied below.
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, [])

    // A new text from the form (for example after a save resets it) replaces the content.
    useEffect(() => {
        const handle = handleRef.current

        if (!handle || value === lastReportedRef.current) {
            return
        }

        quietRef.current = true
        handle.setMarkdown(value)
        quietRef.current = false
        originalRef.current = value
        baselineRef.current = handle.getMarkdown()
        lastReportedRef.current = value
    }, [value, ready])

    useEffect(() => {
        handleRef.current?.setEditable(!disabled)
    }, [disabled, ready])

    useEffect(() => {
        const element = rootRef.current?.querySelector('[contenteditable]')

        element?.setAttribute('aria-describedby', describedBy)
        element?.setAttribute('aria-invalid', String(invalid))
    }, [describedBy, invalid, ready])

    const closeLink = () => {
        setLink(null)
        handleRef.current?.focus()
    }

    return (
        <div
            className={`overflow-hidden rounded-lg border bg-white focus-within:ring-2 focus-within:ring-blue-200 ${
                invalid ? 'border-red-400' : 'border-slate-300 focus-within:border-blue-500'
            } ${disabled ? 'bg-slate-50' : ''}`}
        >
            <MarkdownToolbar
                formats={formats}
                disabled={disabled || !ready}
                controls={editorId}
                onToggle={(format) => {
                    handleRef.current?.toggle(format)
                    handleRef.current?.focus()
                }}
                onLink={openLink}
            />

            <div ref={rootRef} className={contentClass} />

            <LinkDialog
                open={link !== null}
                initialUrl={link?.url ?? ''}
                selectedText={link?.text ?? ''}
                onSave={(href, text) => {
                    handleRef.current?.setLink(href, text || undefined)
                    closeLink()
                }}
                onRemove={() => {
                    handleRef.current?.removeLink()
                    closeLink()
                }}
                onClose={closeLink}
            />
        </div>
    )
}
