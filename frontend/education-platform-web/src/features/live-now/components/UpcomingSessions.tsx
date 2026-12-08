import { CalendarDays } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'

import { groupByDay } from '../day-groups'
import { useStartFromLiveNow } from '../hooks/use-start-from-live-now'
import type { LiveNowUpcomingItem } from '../types'
import { UpcomingSessionItem } from './UpcomingSessionItem'

interface UpcomingSessionsProps {
    items: LiveNowUpcomingItem[] | undefined
    isPending: boolean
    now: number
}

/** The caller's sessions in the next seven days, grouped by day (018 US2, US3; FR-005–FR-009). */
export function UpcomingSessions({ items, isPending, now }: UpcomingSessionsProps) {
    const { t, i18n } = useTranslation()
    const start = useStartFromLiveNow()
    const dayFormat = new Intl.DateTimeFormat(i18n.language, { weekday: 'long', day: 'numeric', month: 'long' })
    const startingId = start.isPending ? start.variables?.sessionId : undefined

    return (
        <section aria-labelledby="live-now-upcoming-title" className="space-y-3">
            <h2 id="live-now-upcoming-title" className="flex items-center gap-2 text-lg font-semibold text-slate-900">
                <CalendarDays aria-hidden="true" className="size-5 text-slate-500" />
                {t('liveNow.upcoming.title')}
            </h2>

            {isPending && (
                <ul className="divide-y divide-slate-100 rounded-xl border border-slate-200 bg-white" aria-busy="true" aria-label={t('common.loading')}>
                    {[0, 1, 2].map(index => (
                        <li key={index} className="animate-pulse space-y-2 p-4" data-testid="live-now-upcoming-skeleton">
                            <div className="h-4 w-1/4 rounded bg-slate-200" />
                            <div className="h-3 w-1/2 rounded bg-slate-100" />
                        </li>
                    ))}
                </ul>
            )}

            {items && items.length === 0 && (
                <div className="rounded-xl border border-slate-200 bg-white p-6 text-center">
                    <p className="text-slate-500">{t('liveNow.upcoming.empty')}</p>
                    <div className="mt-3 flex justify-center gap-4 text-sm font-medium">
                        <Link to="/schedule" className="text-indigo-600 hover:underline">{t('liveNow.upcoming.openSchedule')}</Link>
                        <Link to="/courses" className="text-indigo-600 hover:underline">{t('liveNow.upcoming.openCourses')}</Link>
                    </div>
                </div>
            )}

            {items && items.length > 0 && (
                <div className="space-y-4">
                    {groupByDay(items, now).map(group => (
                        <div key={group.key} className="space-y-2">
                            <h3 className="text-sm font-semibold uppercase tracking-wide text-slate-500">
                                {group.relative
                                    ? `${t(`liveNow.upcoming.${group.relative}`)} · ${dayFormat.format(group.date)}`
                                    : dayFormat.format(group.date)}
                            </h3>
                            <ul className="divide-y divide-slate-100 rounded-xl border border-slate-200 bg-white">
                                {group.items.map(item => (
                                    <UpcomingSessionItem
                                        key={item.sessionId}
                                        item={item}
                                        now={now}
                                        isStarting={startingId === item.sessionId}
                                        onStart={target => start.mutate({ courseId: target.courseId, sessionId: target.sessionId })}
                                    />
                                ))}
                            </ul>
                        </div>
                    ))}

                    <Link to="/schedule" className="inline-block text-sm font-medium text-indigo-600 hover:underline">
                        {t('liveNow.upcoming.seeLater')}
                    </Link>
                </div>
            )}
        </section>
    )
}
