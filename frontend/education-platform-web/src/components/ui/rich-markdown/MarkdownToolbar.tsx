import {
    Bold,
    Code,
    Heading2,
    Heading3,
    Italic,
    Link,
    List,
    ListOrdered,
    TextQuote,
    type LucideIcon,
} from 'lucide-react'
import { useRef, useState, type KeyboardEvent } from 'react'
import { useTranslation } from 'react-i18next'

import type { ActiveFormats, MarkdownFormat } from './markdown-editor-core'

type ToolbarItem = MarkdownFormat | 'link'

interface ToolDefinition {
    item: ToolbarItem
    labelKey: string
    icon: LucideIcon
    /** Keys after Ctrl/Cmd (026 research R2). */
    keys: string[]
}

const tools: ToolDefinition[] = [
    { item: 'heading', labelKey: 'editor.heading', icon: Heading2, keys: ['Alt', '2'] },
    { item: 'subheading', labelKey: 'editor.subheading', icon: Heading3, keys: ['Alt', '3'] },
    { item: 'bold', labelKey: 'editor.bold', icon: Bold, keys: ['B'] },
    { item: 'italic', labelKey: 'editor.italic', icon: Italic, keys: ['I'] },
    { item: 'bulletList', labelKey: 'editor.bulletList', icon: List, keys: ['Shift', '8'] },
    { item: 'orderedList', labelKey: 'editor.orderedList', icon: ListOrdered, keys: ['Shift', '7'] },
    { item: 'link', labelKey: 'editor.link.button', icon: Link, keys: ['K'] },
    { item: 'quote', labelKey: 'editor.quote', icon: TextQuote, keys: ['Shift', 'B'] },
    { item: 'code', labelKey: 'editor.code', icon: Code, keys: ['E'] },
]

const isMac = typeof navigator !== 'undefined' && /Mac|iPhone|iPad/.test(navigator.platform || navigator.userAgent)

function shortcutText(keys: string[]) {
    const names = keys.map((key) => (isMac && key === 'Alt' ? '⌥' : isMac && key === 'Shift' ? '⇧' : key))

    return isMac ? ['⌘', ...names].join('') : ['Ctrl', ...names].join('+')
}

function ariaShortcut(keys: string[]) {
    return [isMac ? 'Meta' : 'Control', ...keys].join('+')
}

interface MarkdownToolbarProps {
    formats: ActiveFormats
    disabled: boolean
    controls: string
    onToggle: (format: MarkdownFormat) => void
    onLink: () => void
}

/**
 * The formatting buttons (026 FR-002, research R2, R8): one tab stop, arrow keys move between buttons,
 * each button says whether its format is on. Buttons keep the editor's selection by not taking focus
 * on mouse down.
 */
export function MarkdownToolbar({ formats, disabled, controls, onToggle, onLink }: MarkdownToolbarProps) {
    const { t } = useTranslation()
    const [current, setCurrent] = useState(0)
    const buttons = useRef<(HTMLButtonElement | null)[]>([])

    const move = (event: KeyboardEvent<HTMLDivElement>) => {
        const last = tools.length - 1
        const next =
            event.key === 'ArrowRight'
                ? (current === last ? 0 : current + 1)
                : event.key === 'ArrowLeft'
                  ? (current === 0 ? last : current - 1)
                  : event.key === 'Home'
                    ? 0
                    : event.key === 'End'
                      ? last
                      : null

        if (next === null) {
            return
        }

        event.preventDefault()
        setCurrent(next)
        buttons.current[next]?.focus()
    }

    return (
        <div
            role="toolbar"
            aria-label={t('editor.toolbar')}
            aria-controls={controls}
            onKeyDown={move}
            className="flex flex-wrap gap-0.5 border-b border-slate-200 bg-slate-50 p-1"
        >
            {tools.map(({ item, labelKey, icon: Icon, keys }, index) => {
                const active = item === 'link' ? formats.link !== null : formats[item]
                const label = t(labelKey)

                return (
                    <button
                        key={item}
                        ref={(element) => {
                            buttons.current[index] = element
                        }}
                        type="button"
                        tabIndex={index === current ? 0 : -1}
                        disabled={disabled}
                        aria-label={label}
                        aria-pressed={active}
                        aria-keyshortcuts={ariaShortcut(keys)}
                        title={`${label} (${shortcutText(keys)})`}
                        onMouseDown={(event) => event.preventDefault()}
                        onFocus={() => setCurrent(index)}
                        onClick={() => (item === 'link' ? onLink() : onToggle(item))}
                        className={`rounded-md p-1.5 focus-visible:outline-2 focus-visible:outline-blue-600 disabled:opacity-50 ${
                            active ? 'bg-blue-100 text-blue-800' : 'text-slate-600 hover:bg-slate-200 hover:text-slate-900'
                        }`}
                    >
                        <Icon aria-hidden="true" className="size-4" />
                    </button>
                )
            })}
        </div>
    )
}
