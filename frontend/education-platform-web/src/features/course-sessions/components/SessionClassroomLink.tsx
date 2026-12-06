import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'
import { MessageSquare, Video } from 'lucide-react'

import { classroomChatPath, classroomPath } from '../../schedule/classroom-link'
import type { CourseSession } from '../types'

/**
 * Join session on a Live session and View chat on a Completed one with chat (017 FR-001, FR-011a;
 * contracts/classroom-ui.md "Entry points"). Nothing before the session was started.
 */
export function SessionClassroomLink({ session }: { session: CourseSession }) {
    const { t } = useTranslation()

    if (!session.classroomId) {
        return null
    }

    if (session.status === 'Live') {
        return (
            <Link
                to={classroomPath(session.classroomId)}
                aria-label={t('sessions.joinSession', { title: session.title })}
                className="inline-flex items-center gap-1.5 rounded-lg bg-emerald-600 px-3 py-1.5 text-sm font-medium text-white hover:bg-emerald-700"
            >
                <Video aria-hidden="true" className="size-4" />
                {t('sessions.join')}
            </Link>
        )
    }

    if (session.status === 'Completed' && session.hasChat) {
        return (
            <Link
                to={classroomChatPath(session.classroomId)}
                aria-label={t('sessions.viewChatOf', { title: session.title })}
                className="inline-flex items-center gap-1.5 rounded-lg border border-slate-300 bg-white px-3 py-1.5 text-sm font-medium text-slate-700 hover:bg-slate-50"
            >
                <MessageSquare aria-hidden="true" className="size-4" />
                {t('sessions.viewChat')}
            </Link>
        )
    }

    return null
}
