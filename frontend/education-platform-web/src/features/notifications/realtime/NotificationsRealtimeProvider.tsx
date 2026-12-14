import { useQueryClient } from '@tanstack/react-query'
import { createContext, useContext, useEffect, useRef, useState, type ReactNode } from 'react'

import { liveNowQueryKeys } from '../../live-now/hooks/use-live-now'
import { questionsQueryKeys } from '../../questions/hooks/use-questions'
import { notificationsApi } from '../api/notifications-api'
import { notificationsQueryKeys } from '../hooks/use-unread-count'
import type { NotificationMessage } from '../types'
import {
    createNotificationsHub,
    NOTIFICATIONS_RECONNECT_DELAYS_MS,
    type NotificationsHubConnection,
} from './notifications-hub'

/** `push`: a hub message; `catch-up`: an item of page 1 read again after a reconnect (research R12). */
export type NotificationSource = 'push' | 'catch-up'

export type NotificationListener = (message: NotificationMessage, source: NotificationSource) => void

/** Page 1 as the bell's list shows it, so the catch-up shares its cache. */
export const CATCH_UP_PAGE_SIZE = 20

interface NotificationsRealtimeContextValue {
    subscribe: (listener: NotificationListener) => () => void
}

const NotificationsRealtimeContext = createContext<NotificationsRealtimeContextValue | null>(null)

interface NotificationsRealtimeProviderProps {
    children: ReactNode
    /** Tests pass a fake hub. */
    createHub?: (beforeConnect: () => Promise<unknown>) => NotificationsHubConnection
}

/**
 * 022 contracts/ui.md "NotificationsRealtimeProvider": keeps one connection to the notifications hub
 * while a signed-in page is open. Every push and reconnect refreshes the notification queries, which stay
 * the source of truth. Connection problems are never shown: the 60-second poll keeps the count right.
 */
export function NotificationsRealtimeProvider({
    children,
    createHub = createNotificationsHub,
}: NotificationsRealtimeProviderProps) {
    const queryClient = useQueryClient()
    const [listeners] = useState(() => new Set<NotificationListener>())
    const [value] = useState<NotificationsRealtimeContextValue>(() => ({
        subscribe: listener => {
            listeners.add(listener)
            return () => listeners.delete(listener)
        },
    }))

    useEffect(() => {
        let stopped = false
        let retryTimer: ReturnType<typeof setTimeout> | undefined

        const refresh = () => {
            void queryClient.invalidateQueries({ queryKey: notificationsQueryKeys.all })
        }

        const emit = (message: NotificationMessage, source: NotificationSource) => {
            for (const listener of listeners) {
                listener(message, source)
            }
        }

        const onMessage = (message: NotificationMessage) => {
            refresh()

            if (message.type === 'SessionStarted') {
                void queryClient.invalidateQueries({ queryKey: liveNowQueryKeys.all })
            }

            // 029 research R14: the Questions tab and its number, if they are open.
            const { courseId } = message.payload
            if ((message.type === 'StudentQuestion' || message.type === 'QuestionAnswered') && typeof courseId === 'string') {
                void queryClient.invalidateQueries({ queryKey: questionsQueryKeys.course(courseId) })
            }

            emit(message, 'push')
        }

        const catchUp = async () => {
            refresh()
            void queryClient.invalidateQueries({ queryKey: liveNowQueryKeys.all })
            void queryClient.invalidateQueries({ queryKey: questionsQueryKeys.all })

            try {
                const page = await queryClient.fetchQuery({
                    queryKey: notificationsQueryKeys.list(1, CATCH_UP_PAGE_SIZE),
                    queryFn: () => notificationsApi.getNotifications(1, CATCH_UP_PAGE_SIZE),
                })

                if (!stopped) {
                    for (const item of page.items) {
                        emit(item, 'catch-up')
                    }
                }
            } catch {
                // The list and the poll recover on their own.
            }
        }

        const hub = createHub(() => notificationsApi.getUnreadCount())
        const unsubscribes = [
            hub.on('NotificationReceived', onMessage),
            hub.on('NotificationUpdated', onMessage),
            hub.on('NotificationsRead', refresh),
        ]

        hub.onReconnected(() => {
            void catchUp()
        })

        // Automatic reconnect covers a dropped connection; a failed first start is retried here.
        const start = (attempt: number) => {
            hub.start().then(
                () => {
                    if (stopped) {
                        void hub.stop().catch(() => undefined)
                    } else if (attempt > 0) {
                        void catchUp()
                    }
                },
                () => {
                    if (stopped) {
                        return
                    }

                    const delay = NOTIFICATIONS_RECONNECT_DELAYS_MS[attempt + 1] ?? 30_000
                    retryTimer = setTimeout(() => start(attempt + 1), delay)
                },
            )
        }

        start(0)

        return () => {
            stopped = true
            clearTimeout(retryTimer)
            unsubscribes.forEach(unsubscribe => unsubscribe())
            void hub.stop().catch(() => undefined)
        }
    }, [createHub, listeners, queryClient])

    return (
        <NotificationsRealtimeContext.Provider value={value}>
            {children}
        </NotificationsRealtimeContext.Provider>
    )
}

/** Calls `listener` for each pushed or caught-up notification while mounted. */
// eslint-disable-next-line react-refresh/only-export-components
export function useNotificationMessages(listener: NotificationListener) {
    const context = useContext(NotificationsRealtimeContext)
    const latest = useRef(listener)

    useEffect(() => {
        latest.current = listener
    })

    useEffect(() => {
        if (!context) {
            return undefined
        }

        return context.subscribe((message, source) => latest.current(message, source))
    }, [context])
}
