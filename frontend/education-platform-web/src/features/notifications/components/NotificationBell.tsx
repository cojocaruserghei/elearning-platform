import { Bell } from 'lucide-react'
import { useCallback, useEffect, useId, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'

import { formatUnreadCount } from '../notification-text'
import { useMarkAllNotificationsRead } from '../hooks/use-notification-mutations'
import { useNotificationSoundSetting } from '../hooks/use-notification-sound-setting'
import { useNotifications } from '../hooks/use-notifications'
import { useOpenNotification } from '../hooks/use-open-notification'
import { useUnreadCount } from '../hooks/use-unread-count'
import { NotificationList } from './NotificationList'

const DROPDOWN_PAGE_SIZE = 20

/**
 * The header bell (011 US1, research R15): the unread count, polled; a dropdown with the latest 20
 * that loads when it opens and marks nothing read by itself. Escape or a click outside closes it and
 * focus returns to the bell.
 */
export function NotificationBell() {
    const { t } = useTranslation()
    const [open, setOpen] = useState(false)
    const menuId = useId()
    const buttonRef = useRef<HTMLButtonElement>(null)
    const panelRef = useRef<HTMLDivElement>(null)

    const { data: count = 0 } = useUnreadCount()
    const list = useNotifications(1, DROPDOWN_PAGE_SIZE, open)
    const markAll = useMarkAllNotificationsRead()
    const [soundOn, setSoundOn] = useNotificationSoundSetting()

    const close = useCallback((returnFocus = true) => {
        setOpen(false)
        if (returnFocus) {
            buttonRef.current?.focus()
        }
    }, [])

    const closeAfterOpen = useCallback(() => close(false), [close])
    const openNotification = useOpenNotification(closeAfterOpen)

    useEffect(() => {
        if (!open) {
            return
        }

        const onKeyDown = (event: KeyboardEvent) => {
            if (event.key === 'Escape') {
                close()
            }
        }

        const onPointerDown = (event: PointerEvent) => {
            const target = event.target as Node
            if (!panelRef.current?.contains(target) && !buttonRef.current?.contains(target)) {
                close(false)
            }
        }

        document.addEventListener('keydown', onKeyDown)
        document.addEventListener('pointerdown', onPointerDown)

        return () => {
            document.removeEventListener('keydown', onKeyDown)
            document.removeEventListener('pointerdown', onPointerDown)
        }
    }, [close, open])

    const label = count > 0
        ? t('notifications.bellLabel', { count })
        : t('common.notifications')

    return (
        <div className="relative">
            <button
                ref={buttonRef}
                type="button"
                aria-label={label}
                aria-haspopup="menu"
                aria-expanded={open}
                aria-controls={open ? menuId : undefined}
                onClick={() => setOpen(value => !value)}
                className="relative rounded-lg p-2 text-slate-500 hover:bg-slate-100 focus:outline-none focus-visible:ring-2 focus-visible:ring-indigo-500"
            >
                <Bell aria-hidden="true" size={20} />

                {count > 0 && (
                    <span
                        aria-hidden="true"
                        className="absolute -right-0.5 -top-0.5 min-w-5 rounded-full bg-indigo-600 px-1 text-center text-[11px] font-semibold leading-5 text-white"
                    >
                        {formatUnreadCount(count)}
                    </span>
                )}
            </button>

            {open && (
                <div
                    ref={panelRef}
                    id={menuId}
                    role="menu"
                    aria-label={t('common.notifications')}
                    className="absolute right-0 z-30 mt-2 w-[22rem] max-w-[calc(100vw-2rem)] rounded-xl border border-slate-200 bg-white shadow-lg"
                >
                    <div className="flex items-center justify-between border-b border-slate-100 px-4 py-3">
                        <p className="text-sm font-semibold text-slate-900">{t('common.notifications')}</p>

                        <button
                            type="button"
                            role="menuitem"
                            disabled={count === 0 || markAll.isPending}
                            onClick={() => markAll.mutate()}
                            className="text-xs font-medium text-indigo-600 hover:text-indigo-800 disabled:cursor-not-allowed disabled:text-slate-400"
                        >
                            {t('notifications.markAllRead')}
                        </button>
                    </div>

                    <div className="max-h-[26rem] overflow-y-auto p-2">
                        {list.isLoading && (
                            <p role="status" className="px-3 py-6 text-center text-sm text-slate-500">
                                {t('common.loading')}
                            </p>
                        )}

                        {list.isError && (
                            <div className="px-3 py-6 text-center text-sm text-slate-500">
                                <p>{t('common.error')}</p>
                                <button
                                    type="button"
                                    onClick={() => list.refetch()}
                                    className="mt-2 font-medium text-indigo-600 hover:text-indigo-800"
                                >
                                    {t('common.retry')}
                                </button>
                            </div>
                        )}

                        {list.data && (
                            <NotificationList items={list.data.items} onOpen={openNotification} itemRole="menuitem" />
                        )}
                    </div>

                    <div className="flex items-center justify-between gap-3 border-t border-slate-100 px-4 py-3">
                        {/* 022 clarification 2: the sound can be turned off, per browser. */}
                        <button
                            type="button"
                            role="menuitemcheckbox"
                            aria-checked={soundOn}
                            onClick={() => setSoundOn(!soundOn)}
                            className="flex items-center gap-2 rounded-lg text-sm text-slate-700 focus:outline-none focus-visible:ring-2 focus-visible:ring-indigo-500"
                        >
                            <span
                                aria-hidden="true"
                                className={`relative inline-flex h-5 w-9 shrink-0 rounded-full transition ${soundOn ? 'bg-indigo-600' : 'bg-slate-300'}`}
                            >
                                <span className={`absolute top-0.5 size-4 rounded-full bg-white shadow transition ${soundOn ? 'left-4.5' : 'left-0.5'}`} />
                            </span>
                            {t('notifications.realtime.sound')}
                        </button>

                        <Link
                            to="/notifications"
                            role="menuitem"
                            onClick={() => close(false)}
                            className="text-sm font-medium text-indigo-600 hover:text-indigo-800"
                        >
                            {t('notifications.seeAll')}
                        </Link>
                    </div>
                </div>
            )}
        </div>
    )
}
