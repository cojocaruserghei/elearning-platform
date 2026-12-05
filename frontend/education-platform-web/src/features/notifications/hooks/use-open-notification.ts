import { useCallback } from 'react'
import { useNavigate } from 'react-router-dom'

import { notificationTarget } from '../notification-target'
import type { AppNotification } from '../types'
import { useMarkNotificationRead } from './use-notification-mutations'

/** Opening a notification marks it read and goes to its target, if it has one. */
export function useOpenNotification(afterOpen?: () => void) {
    const navigate = useNavigate()
    const markRead = useMarkNotificationRead()
    const { mutate } = markRead

    return useCallback((notification: AppNotification) => {
        if (notification.readAt === null) {
            mutate(notification.id)
        }

        afterOpen?.()

        const target = notificationTarget(notification)
        if (target) {
            navigate(target)
        }
    }, [afterOpen, mutate, navigate])
}
