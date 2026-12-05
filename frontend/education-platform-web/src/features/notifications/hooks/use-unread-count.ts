import { useQuery } from '@tanstack/react-query'

import { notificationsApi } from '../api/notifications-api'

export const notificationsQueryKeys = {
    all: ['notifications'] as const,

    unreadCount: () => [...notificationsQueryKeys.all, 'unread-count'] as const,

    list: (pageNumber: number, pageSize: number) =>
        [...notificationsQueryKeys.all, 'list', pageNumber, pageSize] as const,
}

/** Kept apart from `all`, so marking notifications read doesn't reload the preferences. */
export const notificationPreferencesQueryKey = ['notification-preferences'] as const

export const UNREAD_COUNT_POLL_MS = 60_000

/**
 * The bell's count (FR-007, research R12): polled every 60 seconds while the tab is visible, read
 * again when it comes back; errors are retried quietly.
 */
export function useUnreadCount() {
    return useQuery({
        queryKey: notificationsQueryKeys.unreadCount(),
        queryFn: () => notificationsApi.getUnreadCount(),
        select: data => data.count,
        refetchInterval: UNREAD_COUNT_POLL_MS,
        refetchIntervalInBackground: false,
        refetchOnWindowFocus: true,
    })
}
