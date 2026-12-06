import { useState } from 'react'
import { useTranslation } from 'react-i18next'

import { PageContainer } from '../components/ui/PageContainer'
import { PageHeader } from '../components/ui/PageHeader'
import { FinishSessionDialog, type FinishSessionDialogTarget } from '../features/live-classes/components/FinishSessionDialog'
import { LiveSessionRow } from '../features/live-classes/components/LiveSessionRow'
import { useLiveSessions } from '../features/live-classes/hooks/use-live-sessions'
import { useNow } from '../features/live-classes/running-time'

/** 016 User Story 2: every session that is live right now, for Admins, with Join and Finish. */
export function LiveClassesPage() {
    const { t } = useTranslation()
    const [page, setPage] = useState(1)
    const [finishing, setFinishing] = useState<FinishSessionDialogTarget | null>(null)
    const now = useNow()
    const { data, isPending, isError, refetch, isFetching } = useLiveSessions(page)
    const totalPages = data?.totalPages ?? 0

    // A finished session can empty the last page: step back to the last page that still exists.
    if (data && page > 1 && page > totalPages) {
        setPage(Math.max(1, totalPages))
    }

    return (
        <PageContainer>
            <PageHeader
                title={t('liveClasses.title')}
                description={t('liveClasses.subtitle')}
            />

            {isPending && (
                <ul className="divide-y divide-slate-100 rounded-xl border border-slate-200 bg-white" aria-busy="true" aria-label={t('common.loading')}>
                    {[0, 1, 2].map(index => (
                        <li key={index} className="animate-pulse space-y-2 p-4" data-testid="live-session-skeleton">
                            <div className="h-4 w-1/3 rounded bg-slate-200" />
                            <div className="h-3 w-1/2 rounded bg-slate-100" />
                        </li>
                    ))}
                </ul>
            )}

            {isError && !data && (
                <div className="rounded-xl border border-red-200 bg-red-50 p-6">
                    <p className="font-medium text-red-800">{t('liveClasses.error')}</p>
                    <button
                        type="button"
                        onClick={() => void refetch()}
                        disabled={isFetching}
                        className="mt-4 rounded-lg bg-red-700 px-4 py-2 text-sm font-medium text-white hover:bg-red-800 disabled:opacity-50"
                    >
                        {t('common.retry')}
                    </button>
                </div>
            )}

            {data && data.items.length === 0 && (
                <div className="rounded-xl border border-slate-200 bg-white p-8 text-center">
                    <p className="text-slate-500">{t('liveClasses.empty')}</p>
                </div>
            )}

            {data && data.items.length > 0 && (
                <div className="space-y-4">
                    <ul className="divide-y divide-slate-100 rounded-xl border border-slate-200 bg-white">
                        {data.items.map(session => (
                            <LiveSessionRow
                                key={session.sessionId}
                                session={session}
                                now={now}
                                onFinish={item => setFinishing(item)}
                            />
                        ))}
                    </ul>

                    {totalPages > 1 && (
                        <div className="flex items-center justify-between border-t border-slate-200 pt-5">
                            <p className="text-sm text-slate-500">
                                {t('courses.pagination', { currentPage: data.page, totalPages })}
                            </p>

                            <div className="flex items-center gap-2">
                                <button
                                    type="button"
                                    onClick={() => setPage(current => Math.max(1, current - 1))}
                                    disabled={page <= 1}
                                    className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50"
                                >
                                    {t('common.previous')}
                                </button>

                                <button
                                    type="button"
                                    onClick={() => setPage(current => Math.min(totalPages, current + 1))}
                                    disabled={page >= totalPages}
                                    className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50"
                                >
                                    {t('common.next')}
                                </button>
                            </div>
                        </div>
                    )}
                </div>
            )}

            <FinishSessionDialog
                target={finishing}
                onClose={() => setFinishing(null)}
            />
        </PageContainer>
    )
}
