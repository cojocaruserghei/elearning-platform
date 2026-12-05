import { useTranslation } from 'react-i18next'

import type { AppNotification } from '../types'
import { NotificationItem } from './NotificationItem'

interface NotificationListProps {
    items: AppNotification[]
    onOpen: (notification: AppNotification) => void
    itemRole?: 'menuitem'
}

/** Notifications as a list, or the empty state. */
export function NotificationList({ items, onOpen, itemRole }: NotificationListProps) {
    const { t } = useTranslation()

    if (items.length === 0) {
        return <p className="px-3 py-6 text-center text-sm text-slate-500">{t('notifications.empty')}</p>
    }

    return (
        <ul className="space-y-1" role={itemRole ? 'none' : undefined}>
            {items.map(item => (
                <li key={item.id} role={itemRole ? 'none' : undefined}>
                    <NotificationItem notification={item} onOpen={onOpen} role={itemRole} />
                </li>
            ))}
        </ul>
    )
}
