import { useTranslation } from 'react-i18next'

import { StatusBadge } from '../../../../components/ui/StatusBadge'
import { formatSessionTime, formatTimeOfDay } from '../../../../lib/date-time'
import { SessionClassroomLink } from '../../../course-sessions/components/SessionClassroomLink'
import { useCourseSessions } from '../../../course-sessions/hooks/use-course-sessions'
import { upNextSession } from '../../enrolled-course'

/**
 * The Live session, else the next Scheduled one (021 FR-012, FR-013, research R4). Join comes from
 * `SessionClassroomLink`, so it shows only while the session is Live (017).
 */
export function UpNextCard({ courseId }: { courseId: string }) {
    const { t, i18n } = useTranslation()
    const { data: sessions, isLoading, isError, refetch } = useCourseSessions(courseId)
    const session = upNextSession(sessions)

    return (
        <section aria-labelledby="up-next-heading" className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
            <h3 id="up-next-heading" className="text-xs font-semibold tracking-wide text-blue-700 uppercase">
                {t('courses.enrolled.upNext.label')}
            </h3>

            {isLoading && <div className="mt-3 h-16 animate-pulse rounded-lg bg-slate-100" aria-busy="true" aria-label={t('common.loading')} />}

            {isError && (
                <p className="mt-3 text-sm text-red-700">
                    {t('sessions.loadError')}
                    <button type="button" onClick={() => refetch()} className="ml-2 font-medium underline">
                        {t('common.retry')}
                    </button>
                </p>
            )}

            {sessions && !session && <p className="mt-2 text-sm text-slate-500">{t('courses.enrolled.upNext.none')}</p>}

            {session && (
                <div className="mt-2 space-y-3">
                    <div className="flex items-start justify-between gap-3">
                        <p className="font-medium break-words text-slate-900">{session.title}</p>
                        <StatusBadge status={session.status} />
                    </div>
                    <p className="text-sm text-slate-500 tabular-nums">
                        {formatSessionTime(session.startsAt, i18n.language)} – {formatTimeOfDay(session.endsAt, i18n.language)}
                    </p>
                    <div className="border-t border-slate-100 pt-3">
                        {session.status === 'Live'
                            ? <SessionClassroomLink session={session} />
                            : <p className="text-sm text-slate-500">{t('courses.enrolled.upNext.joinWhenStarted')}</p>}
                    </div>
                </div>
            )}
        </section>
    )
}
