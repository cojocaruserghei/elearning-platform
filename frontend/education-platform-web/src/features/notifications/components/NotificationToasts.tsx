import { Bell, X } from 'lucide-react'
import { useCallback, useEffect, useRef, useState, type KeyboardEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { useLocation, useNavigate } from 'react-router-dom'

import { describeNotification } from '../notification-text'
import { notificationIcons } from '../notification-icons'
import { useMarkNotificationRead } from '../hooks/use-notification-mutations'
import { useOpenNotification } from '../hooks/use-open-notification'
import { createAnnouncer, isKnownType, type Announcer } from '../realtime/announce'
import { installSoundUnlock } from '../realtime/notification-sound'
import { useNotificationMessages } from '../realtime/NotificationsRealtimeProvider'
import { playOnce } from '../realtime/sound-gate'
import type { NotificationMessage } from '../types'

/** 022 data-model.md "Notification toast". */
export const NOTIFICATION_TOAST_MS = 5_000
export const MAX_NOTIFICATION_TOASTS = 3

interface ToastEntry {
    key: number
    notification: NotificationMessage
}

/**
 * 022 contracts/ui.md "NotificationToasts": announces pushed notifications in this tab. At most three
 * toasts, newest on top, bottom-left from `sm` and full width above the success toasts below it. Each
 * closes after 5 seconds, a wait that stops while it is hovered or focused and starts over afterwards.
 * Focus is never moved here; a polite live region reads each new title.
 */
export function NotificationToasts() {
    const { t, i18n } = useTranslation()
    const language = i18n.resolvedLanguage ?? i18n.language
    const location = useLocation()
    const [toasts, setToasts] = useState<ToastEntry[]>([])
    const [announced, setAnnounced] = useState<NotificationMessage | null>(null)
    const nextKey = useRef(0)
    const pathname = useRef(location.pathname)
    const announcer = useRef<Announcer | null>(null)

    useEffect(() => {
        pathname.current = location.pathname
    }, [location.pathname])

    useEffect(() => {
        installSoundUnlock()
    }, [])

    const dismiss = useCallback((key: number) => {
        setToasts(current => current.filter(toast => toast.key !== key))
    }, [])

    const title = useCallback((notification: NotificationMessage, language: string) => (
        isKnownType(notification.type)
            ? describeNotification(notification, t, language).title
            : t('notifications.realtime.generic')
    ), [t])

    // One announcer per tab for as long as the layout is mounted, so each notification is announced once.
    useEffect(() => {
        announcer.current = createAnnouncer({
            showToast: notification => {
                const key = ++nextKey.current
                setToasts(current => [{ key, notification }, ...current].slice(0, MAX_NOTIFICATION_TOASTS))
                setAnnounced(notification)
            },
            playSound: key => {
                void playOnce(key)
            },
            isVisible: () => document.visibilityState === 'visible',
            pathname: () => pathname.current,
            now: Date.now,
        })
    }, [])

    useNotificationMessages((message, source) => announcer.current?.(message, source))

    return (
        <section
            aria-label={t('notifications.realtime.region')}
            className="pointer-events-none fixed inset-x-4 bottom-20 z-40 flex flex-col gap-2 sm:inset-x-auto sm:bottom-6 sm:left-6 sm:w-96"
        >
            <p aria-live="polite" className="sr-only">{announced ? title(announced, language) : ''}</p>

            {toasts.map(toast => (
                <NotificationToast
                    key={toast.key}
                    notification={toast.notification}
                    title={title(toast.notification, language)}
                    toastKey={toast.key}
                    onClose={dismiss}
                />
            ))}
        </section>
    )
}

interface NotificationToastProps {
    notification: NotificationMessage
    title: string
    toastKey: number
    onClose: (key: number) => void
}

function NotificationToast({ notification, title, toastKey, onClose: dismiss }: NotificationToastProps) {
    const { t, i18n } = useTranslation()
    const language = i18n.resolvedLanguage ?? i18n.language
    const navigate = useNavigate()
    const onClose = useCallback(() => dismiss(toastKey), [dismiss, toastKey])
    const { mutate: markRead } = useMarkNotificationRead()
    const openNotification = useOpenNotification(onClose)
    const [hovered, setHovered] = useState(false)
    const [focused, setFocused] = useState(false)
    const paused = hovered || focused

    // Each time the pause ends, the full 5 seconds start again.
    useEffect(() => {
        if (paused) {
            return undefined
        }

        const timer = window.setTimeout(onClose, NOTIFICATION_TOAST_MS)
        return () => window.clearTimeout(timer)
    }, [onClose, paused])

    const text = isKnownType(notification.type) ? describeNotification(notification, t, language) : null
    const body = text?.body ?? text?.detail
    const Icon = notificationIcons[notification.type] ?? Bell
    const classroomId = notification.type === 'SessionStarted' && typeof notification.payload.classroomId === 'string'
        ? notification.payload.classroomId
        : null
    const sessionTitle = typeof notification.payload.sessionTitle === 'string' ? notification.payload.sessionTitle : ''

    const join = () => {
        if (notification.readAt === null) {
            markRead(notification.id)
        }

        navigate(`/classrooms/${classroomId}`)
        onClose()
    }

    const onKeyDown = (event: KeyboardEvent<HTMLDivElement>) => {
        if (event.key === 'Escape') {
            event.stopPropagation()
            onClose()
        }
    }

    return (
        <div
            onPointerEnter={() => setHovered(true)}
            onPointerLeave={() => setHovered(false)}
            onFocus={() => setFocused(true)}
            onBlur={event => {
                if (!event.currentTarget.contains(event.relatedTarget as Node | null)) {
                    setFocused(false)
                }
            }}
            onKeyDown={onKeyDown}
            className="pointer-events-auto flex items-start gap-2 rounded-xl border border-slate-200 bg-white p-2 shadow-lg"
        >
            <button
                type="button"
                onClick={() => openNotification(notification)}
                className="flex min-w-0 flex-1 items-start gap-3 rounded-lg p-1 text-left focus:outline-none focus-visible:ring-2 focus-visible:ring-indigo-500"
            >
                <span className="mt-0.5 flex size-8 shrink-0 items-center justify-center rounded-full bg-indigo-50 text-indigo-600">
                    <Icon aria-hidden="true" className="size-4" />
                </span>

                <span className="min-w-0 flex-1">
                    <span title={title} className="block truncate text-sm font-semibold text-slate-900">{title}</span>
                    {body && <span title={body} className="mt-0.5 block truncate text-sm text-slate-600">{body}</span>}
                </span>
            </button>

            {classroomId && (
                <button
                    type="button"
                    onClick={join}
                    aria-label={t('notifications.realtime.joinSession', { title: sessionTitle })}
                    className="mt-1 shrink-0 rounded-lg bg-indigo-600 px-3 py-1.5 text-sm font-medium text-white hover:bg-indigo-700 focus:outline-none focus-visible:ring-2 focus-visible:ring-indigo-500 focus-visible:ring-offset-2"
                >
                    {t('notifications.realtime.join')}
                </button>
            )}

            <button
                type="button"
                onClick={onClose}
                aria-label={t('notifications.realtime.close')}
                className="mt-1 shrink-0 rounded-lg p-1.5 text-slate-500 hover:bg-slate-100 hover:text-slate-700 focus:outline-none focus-visible:ring-2 focus-visible:ring-indigo-500"
            >
                <X aria-hidden="true" className="size-4" />
            </button>
        </div>
    )
}
