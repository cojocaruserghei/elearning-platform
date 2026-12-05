import { useState } from 'react'
import { useTranslation } from 'react-i18next'

import { PageContainer } from '../components/ui/PageContainer'
import { PageHeader } from '../components/ui/PageHeader'
import { NotificationList } from '../features/notifications/components/NotificationList'
import { useMarkAllNotificationsRead } from '../features/notifications/hooks/use-notification-mutations'
import { useNotifications } from '../features/notifications/hooks/use-notifications'
import { useOpenNotification } from '../features/notifications/hooks/use-open-notification'
import { useUnreadCount } from '../features/notifications/hooks/use-unread-count'

const PAGE_SIZE = 20

/** `/notifications`: every notification of the user, 20 per page (011 US1). */
export function NotificationsPage() {
    const { t } = useTranslation()
    const [pageNumber, setPageNumber] = useState(1)
    const { data, isLoading, isError, refetch } = useNotifications(pageNumber, PAGE_SIZE)
    const { data: unread = 0 } = useUnreadCount()
    const markAll = useMarkAllNotificationsRead()
    const openNotification = useOpenNotification()
    const totalPages = data?.totalPages ?? 0

    return (
        <PageContainer>
            <PageHeader
                title={t('notifications.page.title')}
                description={t('notifications.page.description')}
                actions={(
                    <button
                        type="button"
                        disabled={unread === 0 || markAll.isPending}
                        onClick={() => markAll.mutate()}
                        className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50"
                    >
                        {t('notifications.markAllRead')}
                    </button>
                )}
            />

            {isLoading && (
                <div className="rounded-xl border border-slate-200 bg-white p-8 text-center">
                    <p className="text-sm text-slate-500" role="status">{t('common.loading')}</p>
                </div>
            )}

            {isError && (
                <div className="rounded-xl border border-red-200 bg-red-50 p-6">
                    <p className="font-medium text-red-800">{t('common.error')}</p>
                    <button
                        type="button"
                        onClick={() => refetch()}
                        className="mt-4 rounded-lg bg-red-700 px-4 py-2 text-sm font-medium text-white hover:bg-red-800"
                    >
                        {t('common.retry')}
                    </button>
                </div>
            )}

            {data && (
                <div className="space-y-4">
                    <div className="rounded-xl border border-slate-200 bg-white p-2">
                        <NotificationList items={data.items} onOpen={openNotification} />
                    </div>

                    {totalPages > 1 && (
                        <div className="flex items-center justify-between border-t border-slate-200 pt-5">
                            <p className="text-sm text-slate-500">
                                {t('courses.pagination', { currentPage: data.pageNumber, totalPages })}
                            </p>

                            <div className="flex items-center gap-2">
                                <button
                                    type="button"
                                    onClick={() => setPageNumber(page => Math.max(1, page - 1))}
                                    disabled={pageNumber <= 1}
                                    className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50"
                                >
                                    {t('common.previous')}
                                </button>
                                <button
                                    type="button"
                                    onClick={() => setPageNumber(page => Math.min(totalPages, page + 1))}
                                    disabled={pageNumber >= totalPages}
                                    className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50"
                                >
                                    {t('common.next')}
                                </button>
                            </div>
                        </div>
                    )}
                </div>
            )}
        </PageContainer>
    )
}
