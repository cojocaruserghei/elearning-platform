import { useTranslation } from 'react-i18next'

import { formatSessionTime, formatTimeOfDay } from '../format'
import type { CatalogSession } from '../types'

interface CatalogScheduleProps {
    sessions: CatalogSession[]
}

/** The read-only public schedule. Live sessions are marked, but guests get no way to join (006 US2). */
export function CatalogSchedule({ sessions }: CatalogScheduleProps) {
    const { t, i18n } = useTranslation()

    if (sessions.length === 0) {
        return <p className="text-sm text-slate-500">{t('catalog.noSessionsPlanned')}</p>
    }

    const hasLiveSession = sessions.some(session => session.status === 'Live')

    return (
        <div className="space-y-3">
            <ol className="divide-y divide-slate-100 rounded-xl border border-slate-200 bg-white">
                {sessions.map(session => (
                    <li key={session.id} className="flex flex-col gap-1 p-4 sm:flex-row sm:items-center sm:justify-between">
                        <div>
                            <p className="font-medium text-slate-900">{session.title}</p>
                            <p className="text-sm text-slate-500">
                                <time dateTime={session.startsAt}>
                                    {formatSessionTime(session.startsAt, i18n.language)}
                                </time>
                                {' – '}
                                <time dateTime={session.endsAt}>
                                    {formatTimeOfDay(session.endsAt, i18n.language)}
                                </time>
                            </p>
                        </div>

                        {session.status === 'Live' && (
                            <span className="inline-flex w-fit items-center gap-1.5 rounded-full bg-red-50 px-2.5 py-1 text-xs font-semibold text-red-700">
                                <span className="h-2 w-2 rounded-full bg-red-500" aria-hidden="true" />
                                {t('catalog.liveNow')}
                            </span>
                        )}
                    </li>
                ))}
            </ol>

            <p className="text-xs text-slate-500">{t('catalog.timeZoneNote')}</p>

            {hasLiveSession && (
                <p className="text-xs text-slate-500">{t('catalog.liveJoinHint')}</p>
            )}
        </div>
    )
}
