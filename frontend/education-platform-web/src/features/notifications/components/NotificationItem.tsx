import { Bell } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'

import { useLiveNow } from '../../live-now/hooks/use-live-now'

import { formatSessionTime } from '../../../lib/date-time'
import { notificationIcons } from '../notification-icons'
import { describeNotification, formatRelativeTime } from '../notification-text'
import type { AppNotification } from '../types'

interface NotificationItemProps {
    notification: AppNotification
    onOpen: (notification: AppNotification) => void
    /** `menuitem` inside the bell's dropdown. */
    role?: 'menuitem'
}

/**
 * One notification: icon, text from the payload (plain text only, research R4), and a relative time
 * with the exact time in its title (UX CHK005). Unread items are marked with a dot. A "session started"
 * item offers Join beside it while the session is live (022 contracts/ui.md "Join in the list").
 */
export function NotificationItem({ notification, onOpen, role }: NotificationItemProps) {
    const { t, i18n } = useTranslation()
    const language = i18n.resolvedLanguage ?? i18n.language
    const { title, body, detail } = describeNotification(notification, t, language)
    const Icon = notificationIcons[notification.type] ?? Bell
    const unread = notification.readAt === null

    return (
        <div className={`rounded-lg ${unread ? 'bg-indigo-50/60' : ''}`}>
        <button
            type="button"
            role={role}
            onClick={() => onOpen(notification)}
            className="flex w-full items-start gap-3 rounded-lg px-3 py-3 text-left transition hover:bg-slate-50 focus:outline-none focus-visible:ring-2 focus-visible:ring-indigo-500"
        >
            <span className="mt-0.5 flex size-8 shrink-0 items-center justify-center rounded-full bg-slate-100 text-slate-600">
                <Icon aria-hidden="true" className="size-4" />
            </span>

            <span className="min-w-0 flex-1">
                <span className={`block text-sm ${unread ? 'font-semibold text-slate-900' : 'text-slate-700'}`}>
                    {title}
                </span>

                {body && <span className="mt-0.5 block text-sm text-slate-600">{body}</span>}

                {detail && <span className="mt-0.5 block break-words text-xs text-slate-500">{detail}</span>}

                <time
                    dateTime={notification.createdAt}
                    title={formatSessionTime(notification.createdAt, language)}
                    className="mt-1 block text-xs text-slate-400"
                >
                    {formatRelativeTime(notification.createdAt, language)}
                </time>
            </span>

            {unread && (
                <span className="mt-2 size-2 shrink-0 rounded-full bg-indigo-500">
                    <span className="sr-only">{t('notifications.unread')}</span>
                </span>
            )}
        </button>

        {notification.type === 'SessionStarted' && (
            <SessionJoin notification={notification} onOpen={onOpen} role={role} />
        )}
        </div>
    )
}

/**
 * Join while the session is in the caller's live-now list, which holds only sessions they teach or are
 * actively enrolled in; "You can no longer join" once that list loaded without it; nothing while it
 * loads or failed. Join opens the notification, which marks it read and goes to the classroom.
 */
function SessionJoin({ notification, onOpen, role }: NotificationItemProps) {
    const { t } = useTranslation()
    const liveNow = useLiveNow()
    const sessionId = typeof notification.payload.sessionId === 'string' ? notification.payload.sessionId : null
    const classroomId = typeof notification.payload.classroomId === 'string' ? notification.payload.classroomId : null
    const sessionTitle = typeof notification.payload.sessionTitle === 'string' ? notification.payload.sessionTitle : ''

    if (!liveNow.data || !sessionId || !classroomId) {
        return null
    }

    const live = liveNow.data.live.some(item => item.sessionId === sessionId)

    return (
        <div className="flex items-center gap-3 px-3 pb-3 pl-14">
            {live
                ? (
                    <Link
                        to={`/classrooms/${classroomId}`}
                        role={role}
                        aria-label={t('notifications.realtime.joinSession', { title: sessionTitle })}
                        onClick={event => {
                            event.preventDefault()
                            onOpen(notification)
                        }}
                        className="rounded-lg bg-indigo-600 px-3 py-1.5 text-sm font-medium text-white hover:bg-indigo-700 focus:outline-none focus-visible:ring-2 focus-visible:ring-indigo-500 focus-visible:ring-offset-2"
                    >
                        {t('notifications.realtime.join')}
                    </Link>
                )
                : <p className="text-xs text-slate-500">{t('notifications.realtime.cannotJoin')}</p>}
        </div>
    )
}
