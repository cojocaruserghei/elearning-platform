import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'

import { notificationsApi } from '../api/notifications-api'
import type { NotificationPreferences } from '../types'
import { notificationPreferencesQueryKey } from './use-unread-count'

/** The signed-in user's email choice (011 US4). */
export function useNotificationPreferences() {
    return useQuery({
        queryKey: notificationPreferencesQueryKey,
        queryFn: () => notificationsApi.getPreferences(),
    })
}

/** Saves the email choice; the cached value is replaced, then read again. */
export function useUpdateNotificationPreferences() {
    const queryClient = useQueryClient()

    return useMutation({
        mutationFn: (emailNotificationsEnabled: boolean) =>
            notificationsApi.updatePreferences({ emailNotificationsEnabled }),
        onSuccess: (_, emailNotificationsEnabled) => {
            queryClient.setQueryData<NotificationPreferences>(notificationPreferencesQueryKey, current => ({
                emailNotificationsEnabled,
                updatedAt: current?.updatedAt ?? null,
            }))
        },
        onSettled: () => queryClient.invalidateQueries({ queryKey: notificationPreferencesQueryKey }),
    })
}

/** The unsubscribe link's action (011 US4). Works without signing in. */
export function useUnsubscribe() {
    return useMutation({
        mutationFn: (token: string) => notificationsApi.unsubscribe(token),
    })
}
