import type { CSSProperties } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'

import { formatTimeOfDay } from '../../../lib/date-time'
import { classroomPath } from '../classroom-link'
import type { MySession } from '../types'

interface SessionEntryProps {
    session: MySession
    /** `month`: two short lines in a day cell. `block`: a week view block, placed by `style`. */
    variant: 'month' | 'block'
    /** Show "Teaching" on sessions the caller teaches (010 US3); off for Teacher-only users. */
    showTeaching: boolean
    onOpen: (session: MySession) => void
    continuesBefore?: boolean
    continuesAfter?: boolean
    style?: CSSProperties
}

/**
 * One session on the schedule (010 contracts/schedule-page.md, Session entry). The whole entry opens the
 * course; Join is a separate button next to it, so it never triggers the entry.
 */
export function SessionEntry({
    session,
    variant,
    showTeaching,
    onOpen,
    continuesBefore = false,
    continuesAfter = false,
    style,
}: SessionEntryProps) {
    const { t, i18n } = useTranslation()
    const language = i18n.resolvedLanguage ?? i18n.language
    const start = formatTimeOfDay(session.startsAt, language)
    const end = formatTimeOfDay(session.endsAt, language)
    const isLive = session.status === 'Live'
    const teaching = showTeaching && session.isTeaching
    const joinPath = isLive && session.liveClassroomId ? classroomPath(session.liveClassroomId) : null

    const label = t('schedule.sessionLabel', {
        course: session.courseTitle,
        session: session.title,
        start,
        end,
        status: t(`status.${session.status.toLowerCase()}`),
    })

    const tone = isLive
        ? 'border-red-300 bg-red-50 hover:bg-red-100'
        : teaching
            ? 'border-violet-200 bg-violet-50 hover:bg-violet-100'
            : 'border-indigo-200 bg-indigo-50 hover:bg-indigo-100'

    const badges = (
        <>
            {isLive && (
                <span className="inline-flex shrink-0 items-center gap-1 rounded-full bg-red-600 px-1.5 text-[10px] font-semibold uppercase leading-4 text-white">
                    <span aria-hidden="true" className="size-1.5 rounded-full bg-white" />
                    {t('schedule.live')}
                </span>
            )}
            {teaching && (
                <span className="shrink-0 rounded-full bg-violet-600 px-1.5 text-[10px] font-semibold leading-4 text-white">
                    {t('schedule.teaching')}
                </span>
            )}
        </>
    )

    if (variant === 'month') {
        return (
            <div className={`flex items-stretch rounded-md border ${tone}`}>
                <button
                    type="button"
                    aria-label={label}
                    title={label}
                    onClick={() => onOpen(session)}
                    className="min-w-0 flex-1 px-1.5 py-1 text-left text-xs focus:outline-none focus-visible:ring-2 focus-visible:ring-indigo-500"
                >
                    <span className="flex items-center gap-1">
                        <span className="shrink-0 font-semibold text-slate-900">{start}</span>
                        {badges}
                    </span>
                    {/* Its own line, so the badges never squeeze the course title. */}
                    <span className="block truncate font-medium text-slate-800">{session.courseTitle}</span>
                    <span className="block truncate text-slate-600">
                        {session.title} · {session.teacherDisplayName}
                    </span>
                </button>
                {joinPath && <JoinLink path={joinPath} />}
            </div>
        )
    }

    return (
        <div className={`absolute flex flex-col overflow-hidden rounded-md border ${tone}`} style={style}>
            <button
                type="button"
                aria-label={label}
                title={label}
                onClick={() => onOpen(session)}
                className="min-h-0 flex-1 overflow-hidden px-1.5 py-1 text-left text-xs focus:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-indigo-500"
            >
                {continuesBefore && (
                    <span className="block text-[10px] text-slate-500">↑ {t('schedule.continues')}</span>
                )}
                <span className="flex flex-wrap items-center gap-1">
                    <span className="truncate font-semibold text-slate-900">{session.courseTitle}</span>
                    {badges}
                </span>
                <span className="block truncate text-slate-800">{session.title}</span>
                <span className="block truncate text-slate-600">{start}–{end}</span>
                <span className="block truncate text-slate-600">{session.teacherDisplayName}</span>
                {continuesAfter && (
                    <span className="block text-[10px] text-slate-500">{t('schedule.continues')} ↓</span>
                )}
            </button>
            {joinPath && <JoinLink path={joinPath} />}
        </div>
    )
}

function JoinLink({ path }: { path: string }) {
    const { t } = useTranslation()

    return (
        <Link
            to={path}
            className="m-1 shrink-0 self-start rounded bg-red-600 px-2 py-0.5 text-xs font-semibold text-white hover:bg-red-700 focus:outline-none focus-visible:ring-2 focus-visible:ring-red-400"
        >
            {t('schedule.join')}
        </Link>
    )
}
