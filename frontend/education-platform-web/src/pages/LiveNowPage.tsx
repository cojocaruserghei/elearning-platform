import { useTranslation } from 'react-i18next'

import { PageContainer } from '../components/ui/PageContainer'
import { PageHeader } from '../components/ui/PageHeader'
import { LiveNowSection } from '../features/live-now/components/LiveNowSection'
import { UpcomingSessions } from '../features/live-now/components/UpcomingSessions'
import { useLiveNow } from '../features/live-now/hooks/use-live-now'
import { useNow } from '../features/live-classes/running-time'

/** 018 US1–US3: the caller's live sessions with Join, then their next seven days. */
export function LiveNowPage() {
    const { t } = useTranslation()
    // Every 15 seconds, so Start appears soon after its window opens (research R3).
    const now = useNow(15_000)
    const { data, isPending, isError, refetch, isFetching } = useLiveNow()

    return (
        <PageContainer>
            <PageHeader
                title={t('liveNow.title')}
                description={t('liveNow.subtitle')}
            />

            {isError && (
                <div className="mb-6 rounded-xl border border-red-200 bg-red-50 p-4" role="alert">
                    <p className="font-medium text-red-800">{t('liveNow.error')}</p>
                    <button
                        type="button"
                        onClick={() => void refetch()}
                        disabled={isFetching}
                        className="mt-3 rounded-lg bg-red-700 px-4 py-2 text-sm font-medium text-white hover:bg-red-800 disabled:opacity-50"
                    >
                        {t('common.retry')}
                    </button>
                </div>
            )}

            {!(isError && !data) && (
                <div className="space-y-8">
                    <LiveNowSection items={data?.live} isPending={isPending} now={now} />
                    <UpcomingSessions items={data?.upcoming} isPending={isPending} now={now} />
                </div>
            )}
        </PageContainer>
    )
}
