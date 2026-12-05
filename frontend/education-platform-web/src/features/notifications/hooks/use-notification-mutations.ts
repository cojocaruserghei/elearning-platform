import { useMutation, useQueryClient } from '@tanstack/react-query'

import { notificationsApi } from '../api/notifications-api'
import { notificationsQueryKeys } from './use-unread-count'

/** Marks one notification read; the count and lists are read again. */
export function useMarkNotificationRead() {
    const queryClient = useQueryClient()

    return useMutation({
        mutationFn: (id: string) => notificationsApi.markRead(id),
        onSettled: () => queryClient.invalidateQueries({ queryKey: notificationsQueryKeys.all }),
    })
}

/** Marks every unread notification read. */
export function useMarkAllNotificationsRead() {
    const queryClient = useQueryClient()

    return useMutation({
        mutationFn: () => notificationsApi.markAllRead(),
        onSettled: () => queryClient.invalidateQueries({ queryKey: notificationsQueryKeys.all }),
    })
}
