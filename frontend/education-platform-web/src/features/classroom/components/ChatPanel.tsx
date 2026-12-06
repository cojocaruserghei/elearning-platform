import { useLayoutEffect, useRef, useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { ArrowDown, Paperclip, Send } from 'lucide-react'

import { CharacterCounter } from '../../../components/ui/CharacterCounter'
import type { ClassroomChatMessage } from '../types'
import { ChatMessageItem } from './ChatMessageItem'

/** 004 FR-013: a chat message is at most 2,000 characters. */
export const CHAT_MAX_LENGTH = 2000

interface ChatPanelProps {
    courseId: string
    messages: ClassroomChatMessage[]
    currentUserId: string | null
    /** The session ended: the history stays, the input goes. */
    readOnly: boolean
    /** Sends the text; resolves with the hub's error message, or null when it was sent. */
    onSend: (content: string) => Promise<string | null>
    /** The course's teacher only (FR-014). */
    onShare?: () => void
}

const NEAR_BOTTOM_PX = 48

/**
 * The live chat (017 contracts/classroom-ui.md "Chat panel"). New messages scroll into view while the
 * reader is at the bottom; otherwise a "New messages" marker appears. Text that fails to send stays in
 * the input with the hub's message.
 */
export function ChatPanel({ courseId, messages, currentUserId, readOnly, onSend, onShare }: ChatPanelProps) {
    const { t } = useTranslation()
    const listRef = useRef<HTMLDivElement>(null)
    const [atBottom, setAtBottom] = useState(true)
    const [seenCount, setSeenCount] = useState(0)
    const [text, setText] = useState('')
    const [error, setError] = useState<string | null>(null)
    const [sending, setSending] = useState(false)
    const trimmed = text.trim()
    const tooLong = text.length > CHAT_MAX_LENGTH
    const hasUnread = !atBottom && messages.length > seenCount

    // Keep the newest message in view while the reader is at the bottom.
    useLayoutEffect(() => {
        const list = listRef.current

        if (list && atBottom) {
            list.scrollTop = list.scrollHeight
        }
    }, [messages, atBottom])

    const onScroll = () => {
        const list = listRef.current

        if (!list) return

        const bottom = list.scrollHeight - list.scrollTop - list.clientHeight <= NEAR_BOTTOM_PX
        setAtBottom(bottom)

        if (!bottom) {
            setSeenCount(current => Math.max(current, messages.length))
        }
    }

    const scrollToEnd = () => {
        const list = listRef.current

        if (list) list.scrollTop = list.scrollHeight

        setAtBottom(true)
        setSeenCount(messages.length)
    }

    const submit = async (event: FormEvent) => {
        event.preventDefault()

        if (trimmed.length === 0 || tooLong || sending) return

        setSending(true)
        setError(null)
        const failure = await onSend(trimmed)
        setSending(false)

        if (failure) {
            setError(failure)
        } else {
            setText('')
            scrollToEnd()
        }
    }

    return (
        <section aria-labelledby="chat-title" className="flex h-full min-h-80 flex-col rounded-xl border border-slate-200 bg-white">
            <h2 id="chat-title" className="border-b border-slate-200 px-4 py-2 text-sm font-semibold text-slate-900">
                {t('classroom.chat.title')}
            </h2>

            <div className="relative min-h-0 flex-1">
                <div
                    ref={listRef}
                    onScroll={onScroll}
                    role="log"
                    aria-live="polite"
                    aria-label={t('classroom.chat.title')}
                    tabIndex={0}
                    className="absolute inset-0 overflow-y-auto px-4 py-3"
                >
                    {messages.length === 0
                        ? <p className="text-sm text-slate-500">{t('classroom.chat.empty')}</p>
                        : (
                            <ul className="space-y-3">
                                {messages.map(message => (
                                    <ChatMessageItem
                                        key={message.id}
                                        courseId={courseId}
                                        message={message}
                                        isOwn={message.senderId === currentUserId}
                                    />
                                ))}
                            </ul>
                        )}
                </div>

                {hasUnread && (
                    <button
                        type="button"
                        onClick={scrollToEnd}
                        className="absolute bottom-2 left-1/2 inline-flex -translate-x-1/2 items-center gap-1 rounded-full bg-blue-600 px-3 py-1 text-xs font-medium text-white shadow"
                    >
                        <ArrowDown aria-hidden="true" className="size-3" />
                        {t('classroom.chat.newMessages')}
                    </button>
                )}
            </div>

            {readOnly ? (
                <p className="border-t border-slate-200 px-4 py-3 text-sm text-slate-600">{t('classroom.chat.closed')}</p>
            ) : (
                <form onSubmit={event => void submit(event)} className="space-y-1 border-t border-slate-200 p-3">
                    <div className="flex items-end gap-2">
                        {onShare && (
                            <button
                                type="button"
                                onClick={onShare}
                                aria-label={t('classroom.share.open')}
                                title={t('classroom.share.open')}
                                className="rounded-lg p-2 text-slate-600 hover:bg-slate-100"
                            >
                                <Paperclip aria-hidden="true" className="size-5" />
                            </button>
                        )}
                        <label htmlFor="chat-input" className="sr-only">{t('classroom.chat.placeholder')}</label>
                        <textarea
                            id="chat-input"
                            rows={2}
                            value={text}
                            placeholder={t('classroom.chat.placeholder')}
                            aria-describedby="chat-counter"
                            aria-invalid={tooLong}
                            onChange={event => setText(event.target.value)}
                            onKeyDown={event => {
                                if (event.key === 'Enter' && !event.shiftKey) {
                                    event.preventDefault()
                                    void submit(event)
                                }
                            }}
                            className="min-h-10 flex-1 resize-none rounded-lg border border-slate-300 px-3 py-2 text-sm"
                        />
                        <button
                            type="submit"
                            disabled={trimmed.length === 0 || tooLong || sending}
                            aria-label={t('classroom.chat.send')}
                            title={t('classroom.chat.send')}
                            className="rounded-lg bg-blue-600 p-2 text-white hover:bg-blue-700 disabled:opacity-50"
                        >
                            <Send aria-hidden="true" className="size-5" />
                        </button>
                    </div>
                    <div className="flex items-center justify-between gap-2">
                        {error ? <p role="alert" className="text-xs text-red-700">{error}</p> : <span />}
                        <CharacterCounter id="chat-counter" length={text.length} limit={CHAT_MAX_LENGTH} />
                    </div>
                </form>
            )}
        </section>
    )
}
