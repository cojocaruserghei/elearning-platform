import { useTranslation } from 'react-i18next'

import { showLinked } from '../../../lib/show-linked'
import { isMaterialMessage } from '../chat-messages'
import type { ClassroomChatMessage } from '../types'
import { AttachmentCard } from './AttachmentCard'

interface ChatMessageItemProps {
    courseId: string
    message: ClassroomChatMessage
    isOwn?: boolean
    /** The read-only chat page shows the date too. */
    withDate?: boolean
    /** The message a link names (029): `marked`, or `shown` to scroll to it too. */
    linked?: 'marked' | 'shown'
}

export function ChatMessageItem({ courseId, message, isOwn = false, withDate = false, linked }: ChatMessageItemProps) {
    const { t, i18n } = useTranslation()
    const sentAt = new Date(message.sentAt)
    const time = new Intl.DateTimeFormat(i18n.language, withDate
        ? { dateStyle: 'medium', timeStyle: 'short' }
        : { timeStyle: 'short' }).format(sentAt)

    return (
        <li
            ref={linked === 'shown' ? showLinked : undefined}
            tabIndex={linked ? -1 : undefined}
            className={`text-sm ${linked ? 'rounded-lg border border-amber-300 bg-amber-50 p-2' : ''}`}
        >
            {linked && <p className="mb-1 text-xs font-medium text-amber-800">{t('classroom.chatPage.linked')}</p>}
            <p className="flex items-baseline gap-2">
                <span className={`font-medium ${isOwn ? 'text-blue-700' : 'text-slate-900'}`}>{message.senderDisplayName}</span>
                <time dateTime={message.sentAt} className="text-xs text-slate-500">{time}</time>
            </p>
            {message.content && <p className="whitespace-pre-wrap break-words text-slate-800">{message.content}</p>}
            {isMaterialMessage(message) && <AttachmentCard courseId={courseId} material={message.sharedMaterial ?? null} />}
        </li>
    )
}
