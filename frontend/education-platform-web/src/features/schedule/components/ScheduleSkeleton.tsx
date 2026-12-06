import { useTranslation } from 'react-i18next'

import type { ScheduleView } from '../types'

interface ScheduleSkeletonProps {
    view: ScheduleView
    narrow: boolean
}

/** The first load: a placeholder in the shape of the current grid (contracts/schedule-page.md, States). */
export function ScheduleSkeleton({ view, narrow }: ScheduleSkeletonProps) {
    const { t } = useTranslation()

    return (
        <div className="animate-pulse rounded-xl border border-slate-200 bg-white p-2" role="status">
            <span className="sr-only">{t('common.loading')}</span>

            {view === 'month' ? (
                <div className="grid grid-cols-7 gap-1">
                    {Array.from({ length: 42 }, (_, index) => (
                        <div key={index} className="h-24 rounded bg-slate-100" />
                    ))}
                </div>
            ) : (
                <div className="flex gap-1">
                    {Array.from({ length: narrow ? 1 : 7 }, (_, index) => (
                        <div key={index} className="h-96 flex-1 rounded bg-slate-100" />
                    ))}
                </div>
            )}
        </div>
    )
}
