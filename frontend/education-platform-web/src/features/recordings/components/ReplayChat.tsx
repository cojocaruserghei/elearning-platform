import { useEffect, useMemo, useRef } from 'react'
import { useTranslation } from 'react-i18next'

import { formatTimeOfDay } from '../../../lib/date-time'
import { visibleMessages } from '../replay'
import type { RecordingChatMessage } from '../types'

/**
 * The session chat in time with the video (research R8): messages sent up to the current position,
 * newest at the bottom. Seeking back hides later messages again.
 */
export function ReplayChat({ messages, currentTime }: { messages: readonly RecordingChatMessage[]; currentTime: number }) {
    const { t, i18n } = useTranslation()
    const visible = useMemo(() => visibleMessages(messages, currentTime), [messages, currentTime])
    const listRef = useRef<HTMLOListElement>(null)

    useEffect(() => {
        const list = listRef.current
        if (list) {
            list.scrollTop = list.scrollHeight
        }
    }, [visible.length])

    return (
        <section aria-labelledby="replay-chat-heading" className="flex min-h-0 flex-col rounded-xl border border-slate-200 bg-white">
            <h3 id="replay-chat-heading" className="border-b border-slate-200 px-4 py-2 text-sm font-semibold text-slate-900">
                {t('recordings.chat.heading')}
            </h3>
            {messages.length === 0
                ? <p className="p-4 text-sm text-slate-500">{t('recordings.chat.empty')}</p>
                : (
                    <ol ref={listRef} aria-live="polite" className="max-h-96 min-h-0 flex-1 space-y-2 overflow-y-auto p-4 lg:max-h-none">
                        {visible.map(message => (
                            <li key={message.id} className="text-sm">
                                <p className="text-slate-500">
                                    <span className="font-medium text-slate-800">{message.senderDisplayName}</span>
                                    {' · '}
                                    <time dateTime={message.sentAt}>{formatTimeOfDay(message.sentAt, i18n.language)}</time>
                                </p>
                                <p className="break-words whitespace-pre-wrap text-slate-900">{message.content}</p>
                            </li>
                        ))}
                    </ol>
                )}
        </section>
    )
}
