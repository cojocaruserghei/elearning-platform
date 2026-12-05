import { keepPreviousData, useQuery } from '@tanstack/react-query'

import { notificationsApi } from '../api/notifications-api'
import { notificationsQueryKeys } from './use-unread-count'

/** One page of the caller's notifications, newest first. */
export function useNotifications(pageNumber: number, pageSize: number, enabled = true) {
    return useQuery({
        queryKey: notificationsQueryKeys.list(pageNumber, pageSize),
        queryFn: () => notificationsApi.getNotifications(pageNumber, pageSize),
        placeholderData: keepPreviousData,
        enabled,
    })
}
