import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'
import { Eye, Square } from 'lucide-react'

import { runningTimeLabel } from '../running-time'
import type { LiveSession } from '../types'

interface LiveSessionRowProps {
    session: LiveSession
    now: number
    onFinish: (session: LiveSession) => void
}

/** One live session on the Admin's Live classes page (016 contracts/admin-ui.md "Live classes page"). */
export function LiveSessionRow({ session, now, onFinish }: LiveSessionRowProps) {
    const { t, i18n } = useTranslation()
    const running = runningTimeLabel(session.startedAt, now)
    const startedAt = new Date(session.startedAt).toLocaleTimeString(i18n.language, { hour: '2-digit', minute: '2-digit' })

    return (
        <li className="flex flex-col gap-3 p-4 sm:flex-row sm:items-center sm:justify-between">
            <div className="min-w-0 space-y-1">
                <p className="truncate font-medium text-slate-900">
                    <Link to={`/courses/${session.courseId}`} className="hover:underline">
                        {session.courseTitle}
                    </Link>
                </p>
                <p className="truncate text-sm text-slate-700">{session.sessionTitle}</p>
                <p className="text-sm text-slate-500">
                    {session.teacherDisplayName || t('courses.unknownTeacher')}
                    {' · '}
                    {t('liveClasses.startedAt', { time: startedAt })}
                    {' · '}
                    <span className="inline-flex items-center gap-1 font-medium text-red-700">
                        <span aria-hidden="true" className="size-2 rounded-full bg-red-600" />
                        {t(running.key, running.values)}
                    </span>
                </p>
            </div>

            <div className="flex shrink-0 gap-2">
                <Link
                    to={`/live-classes/${session.liveClassroomId}/watch`}
                    className="inline-flex items-center gap-1.5 rounded-lg border border-slate-300 px-3 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
                >
                    <Eye aria-hidden="true" className="size-4" />
                    {t('liveClasses.join')}
                    <span className="sr-only">: {session.sessionTitle}</span>
                </Link>

                <button
                    type="button"
                    onClick={() => onFinish(session)}
                    className="inline-flex items-center gap-1.5 rounded-lg bg-red-600 px-3 py-2 text-sm font-medium text-white hover:bg-red-700"
                >
                    <Square aria-hidden="true" className="size-4" />
                    {t('liveClasses.finish')}
                    <span className="sr-only">: {session.sessionTitle}</span>
                </button>
            </div>
        </li>
    )
}
