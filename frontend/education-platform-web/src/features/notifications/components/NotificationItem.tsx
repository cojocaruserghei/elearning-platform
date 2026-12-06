import { Bell, BookOpen, CalendarClock, CalendarPlus, CalendarX, CircleAlert, FileText, Mail, Radio, Video } from 'lucide-react'
import type { LucideIcon } from 'lucide-react'
import { useTranslation } from 'react-i18next'

import { formatSessionTime } from '../../../lib/date-time'
import { describeNotification, formatRelativeTime } from '../notification-text'
import type { AppNotification } from '../types'

const icons: Record<string, LucideIcon> = {
    DailyDigest: CalendarClock,
    SessionScheduled: CalendarPlus,
    SessionRescheduled: CalendarClock,
    SessionCancelled: CalendarX,
    MaterialAdded: FileText,
    FaqUpdated: BookOpen,
    MaterialRejected: CircleAlert,
    RecordingAvailable: Video,
    InvitationReceived: Mail,
    SessionStarted: Radio,
}

interface NotificationItemProps {
    notification: AppNotification
    onOpen: (notification: AppNotification) => void
    /** `menuitem` inside the bell's dropdown. */
    role?: 'menuitem'
}

/**
 * One notification: icon, text from the payload (plain text only, research R4), and a relative time
 * with the exact time in its title (UX CHK005). Unread items are marked with a dot.
 */
export function NotificationItem({ notification, onOpen, role }: NotificationItemProps) {
    const { t, i18n } = useTranslation()
    const language = i18n.resolvedLanguage ?? i18n.language
    const { title, body, detail } = describeNotification(notification, t, language)
    const Icon = icons[notification.type] ?? Bell
    const unread = notification.readAt === null

    return (
        <button
            type="button"
            role={role}
            onClick={() => onOpen(notification)}
            className={`flex w-full items-start gap-3 rounded-lg px-3 py-3 text-left transition hover:bg-slate-50 focus:outline-none focus-visible:ring-2 focus-visible:ring-indigo-500 ${unread ? 'bg-indigo-50/60' : ''}`}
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
    )
}
