import { apiClient } from '../../../lib/api-client'

import type {
    GetNotificationsResponse,
    NotificationPreferences,
    UnreadCountResponse,
    UpdateNotificationPreferencesRequest,
} from '../types'

/** 011's inbox, preference and unsubscribe endpoints (contracts/notifications-api.md). */
export const notificationsApi = {
    getNotifications(pageNumber: number, pageSize: number): Promise<GetNotificationsResponse> {
        const query = new URLSearchParams({
            pageNumber: String(pageNumber),
            pageSize: String(pageSize),
        })

        return apiClient.get<GetNotificationsResponse>(`/api/me/notifications?${query.toString()}`)
    },

    getUnreadCount(): Promise<UnreadCountResponse> {
        return apiClient.get<UnreadCountResponse>('/api/me/notifications/unread-count')
    },

    markRead(id: string): Promise<void> {
        return apiClient.post<void>(`/api/me/notifications/${id}/read`)
    },

    markAllRead(): Promise<void> {
        return apiClient.post<void>('/api/me/notifications/read-all')
    },

    getPreferences(): Promise<NotificationPreferences> {
        return apiClient.get<NotificationPreferences>('/api/me/notification-preferences')
    },

    updatePreferences(request: UpdateNotificationPreferencesRequest): Promise<void> {
        return apiClient.put<void>('/api/me/notification-preferences', request)
    },

    /** Anonymous: the token is the only proof (research R9). */
    unsubscribe(token: string): Promise<void> {
        return apiClient.post<void>(`/api/notifications/unsubscribe?token=${encodeURIComponent(token)}`)
    },
}
