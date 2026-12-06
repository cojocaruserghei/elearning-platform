import { useLayoutEffect, useRef } from 'react'
import { useTranslation } from 'react-i18next'

import type { ClassroomMessage } from '../types'

interface ObserverChatProps {
    messages: ClassroomMessage[]
    isLoading: boolean
    hasEarlier: boolean
    isLoadingEarlier: boolean
    onLoadEarlier: () => void
}

const BOTTOM_SLACK_PX = 24

/**
 * The read-only chat of the view-only screen: author, time and text, newest at the bottom. It follows new
 * messages only when the Admin is already at the bottom, and keeps the place when earlier ones load.
 */
export function ObserverChat({ messages, isLoading, hasEarlier, isLoadingEarlier, onLoadEarlier }: ObserverChatProps) {
    const { t, i18n } = useTranslation()
    const listRef = useRef<HTMLOListElement>(null)
    const atBottomRef = useRef(true)
    const previous = useRef({ firstId: undefined as string | undefined, scrollHeight: 0 })

    useLayoutEffect(() => {
        const list = listRef.current

        if (!list) return

        const firstId = messages[0]?.id

        if (previous.current.firstId !== undefined && firstId !== previous.current.firstId && !atBottomRef.current) {
            // Earlier messages were added above: keep what the Admin was reading in place.
            list.scrollTop += list.scrollHeight - previous.current.scrollHeight
        } else if (atBottomRef.current) {
            list.scrollTop = list.scrollHeight
        }

        previous.current = { firstId, scrollHeight: list.scrollHeight }
    }, [messages])

    const onScroll = () => {
        const list = listRef.current

        if (!list) return

        atBottomRef.current = list.scrollHeight - list.scrollTop - list.clientHeight <= BOTTOM_SLACK_PX

        if (list.scrollTop === 0 && hasEarlier && !isLoadingEarlier) {
            onLoadEarlier()
        }
    }

    const time = new Intl.DateTimeFormat(i18n.language, { hour: '2-digit', minute: '2-digit' })

    return (
        <section aria-labelledby="observer-chat-title" className="flex max-h-[32rem] min-h-64 flex-col rounded-xl border border-slate-200 bg-white">
            <h2 id="observer-chat-title" className="border-b border-slate-200 px-4 py-3 text-sm font-semibold text-slate-900">
                {t('liveClasses.watch.chatTitle')}
            </h2>

            {hasEarlier && (
                <button
                    type="button"
                    onClick={onLoadEarlier}
                    disabled={isLoadingEarlier}
                    className="mx-4 mt-2 rounded-md border border-slate-200 px-3 py-1 text-xs text-slate-600 hover:bg-slate-50 disabled:opacity-50"
                >
                    {isLoadingEarlier ? t('common.loading') : t('liveClasses.watch.loadEarlier')}
                </button>
            )}

            {isLoading && <p className="px-4 py-3 text-sm text-slate-500" role="status">{t('common.loading')}</p>}

            {!isLoading && messages.length === 0 && (
                <p className="px-4 py-3 text-sm text-slate-500">{t('liveClasses.watch.noMessages')}</p>
            )}

            <ol
                ref={listRef}
                onScroll={onScroll}
                aria-live="polite"
                className="flex-1 space-y-3 overflow-y-auto px-4 py-3"
            >
                {messages.map(message => (
                    <li key={message.id} className="text-sm">
                        <p className="flex items-baseline gap-2">
                            <span className="font-medium text-slate-900">{message.senderDisplayName}</span>
                            <time dateTime={message.sentAt} className="text-xs text-slate-400">
                                {time.format(new Date(message.sentAt))}
                            </time>
                        </p>
                        <p className="break-words whitespace-pre-wrap text-slate-700">{message.content}</p>
                    </li>
                ))}
            </ol>
        </section>
    )
}
