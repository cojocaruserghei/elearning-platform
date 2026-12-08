import { useTranslation } from 'react-i18next'

import { StatusBadge } from '../../../../components/ui/StatusBadge'
import { formatSessionTime, formatTimeOfDay } from '../../../../lib/date-time'
import { SessionClassroomLink } from '../../../course-sessions/components/SessionClassroomLink'
import { useCourseSessions } from '../../../course-sessions/hooks/use-course-sessions'

/**
 * Every session of the course, as on today's student view: Join on a Live session, View chat on a Completed
 * one with chat (021 FR-007, 017). `asTab` hides the heading, which the tab names.
 */
export function SessionsOverview({ courseId, asTab = false }: { courseId: string; asTab?: boolean }) {
    const { t, i18n } = useTranslation()
    const { data: sessions, isLoading, isError, refetch } = useCourseSessions(courseId)

    return (
        <section aria-labelledby="sessions-heading" className="space-y-3">
            <h3 id="sessions-heading" className={asTab ? 'sr-only' : 'text-lg font-semibold text-slate-900'}>
                {t('sessions.heading')}
            </h3>

            {isLoading && <div className="h-16 animate-pulse rounded-lg bg-slate-100" aria-busy="true" aria-label={t('common.loading')} />}

            {isError && (
                <div className="rounded-lg border border-red-200 bg-red-50 p-4 text-sm text-red-700">
                    {t('sessions.loadError')}
                    <button type="button" onClick={() => refetch()} className="ml-3 font-medium underline">
                        {t('common.retry')}
                    </button>
                </div>
            )}

            {sessions && sessions.length === 0 && <p className="text-sm text-slate-500">{t('sessions.empty')}</p>}

            {sessions && sessions.length > 0 && (
                <ul className="divide-y divide-slate-100 rounded-xl border border-slate-200 bg-white">
                    {sessions.map(session => (
                        <li key={session.id} className="flex flex-wrap items-center justify-between gap-3 px-4 py-3">
                            <div className="min-w-0">
                                <div className="flex flex-wrap items-center gap-2">
                                    <p className="font-medium break-words text-slate-900">{session.title}</p>
                                    <StatusBadge status={session.status} />
                                </div>
                                <p className="text-sm text-slate-500 tabular-nums">
                                    {formatSessionTime(session.startsAt, i18n.language)} – {formatTimeOfDay(session.endsAt, i18n.language)}
                                </p>
                            </div>
                            <SessionClassroomLink session={session} />
                        </li>
                    ))}
                </ul>
            )}
        </section>
    )
}
