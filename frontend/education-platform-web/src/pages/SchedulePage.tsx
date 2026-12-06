import { useCallback, useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'

import { PageContainer } from '../components/ui/PageContainer'
import { PageHeader } from '../components/ui/PageHeader'
import { useCurrentUser } from '../features/auth/hooks/use-current-user'
import {
    parseScheduleParams,
    sessionsByStartDay,
    shiftAnchor,
    startOfDay,
    toDateKey,
    visibleRange,
    weekSegments,
} from '../features/schedule/calendar'
import { MonthView } from '../features/schedule/components/MonthView'
import { ScheduleSkeleton } from '../features/schedule/components/ScheduleSkeleton'
import { ScheduleToolbar } from '../features/schedule/components/ScheduleToolbar'
import { WeekView } from '../features/schedule/components/WeekView'
import { useMySessions } from '../features/schedule/hooks/use-my-sessions'
import { useNarrowScreen } from '../features/schedule/hooks/use-narrow-screen'
import type { MySession, ScheduleView } from '../features/schedule/types'

/** "Europe/Chisinau (EET)": the browser's zone and its short name in the active language (FR-003). */
function timeZoneLabel(language: string, at: Date): string {
    const format = new Intl.DateTimeFormat(language, { timeZoneName: 'short' })
    const zone = format.resolvedOptions().timeZone
    const short = format.formatToParts(at).find(part => part.type === 'timeZoneName')?.value

    return short && short !== zone ? `${zone} (${short})` : zone
}

/**
 * Upper-cases only the first letter ("декабрь 2026 г." → "Декабрь 2026 г."). CSS `capitalize` would
 * upper-case every word, including "г." and Romanian month names.
 */
function capitalizeFirst(text: string, language: string): string {
    return text.charAt(0).toLocaleUpperCase(language) + text.slice(1)
}

function rangeTitle(view: ScheduleView, anchor: Date, days: Date[], language: string): string {
    if (view === 'month') {
        return capitalizeFirst(new Intl.DateTimeFormat(language, { month: 'long', year: 'numeric' }).format(anchor), language)
    }

    if (days.length === 1) {
        return capitalizeFirst(new Intl.DateTimeFormat(language, { dateStyle: 'full' }).format(days[0]), language)
    }

    return new Intl.DateTimeFormat(language, { day: 'numeric', month: 'short', year: 'numeric' })
        .formatRange(days[0], days[days.length - 1])
}

/** `/schedule`: the caller's upcoming sessions in a month or week calendar (spec 010). */
export function SchedulePage() {
    const { t, i18n } = useTranslation()
    const language = i18n.resolvedLanguage ?? i18n.language
    const navigate = useNavigate()
    const [searchParams, setSearchParams] = useSearchParams()
    const narrow = useNarrowScreen()
    const { data: currentUser } = useCurrentUser()
    const [openedAt] = useState(() => Date.now())

    const today = useMemo(() => startOfDay(new Date(openedAt)), [openedAt])
    const { view, anchor } = useMemo(
        () => parseScheduleParams(searchParams, narrow, today),
        [searchParams, narrow, today],
    )
    const range = useMemo(() => visibleRange(view, anchor, narrow, language), [view, anchor, narrow, language])

    const { sessions, data, dataUpdatedAt, isPending, isError, isFetching, isPlaceholderData, refetch } =
        useMySessions(range.requestFrom, range.requestTo)

    // The time of the last fetch: moves the "now" line and the empty-state check on every refetch.
    const now = useMemo(() => new Date(dataUpdatedAt || openedAt), [dataUpdatedAt, openedAt])

    // A Teacher-only user teaches every entry, so the label only helps Students and Admins (US3).
    const roles = currentUser?.roles ?? []
    const showTeaching = roles.includes('Student') || roles.includes('Admin')

    const setView = useCallback((nextView: ScheduleView, nextAnchor: Date) => {
        setSearchParams({ view: nextView, date: toDateKey(nextAnchor) })
    }, [setSearchParams])

    const openSession = useCallback((session: MySession) => {
        navigate(`/courses/${session.courseId}`)
    }, [navigate])

    const firstDay = range.days[0]
    const lastDay = range.days[range.days.length - 1]
    const visibleSessions = sessions.filter(session => {
        const start = new Date(session.startsAt)
        const end = new Date(session.endsAt)

        return view === 'month'
            ? start >= firstDay && startOfDay(start) <= lastDay
            : end > firstDay && start < new Date(lastDay.getFullYear(), lastDay.getMonth(), lastDay.getDate() + 1)
    })
    const isEmpty = data !== undefined && !isPlaceholderData && visibleSessions.length === 0
    const isPast = lastDay < startOfDay(now)

    return (
        <PageContainer>
            <PageHeader title={t('schedule.title')} description={t('pages.schedule.subtitle')} />

            <ScheduleToolbar
                view={view}
                narrow={narrow}
                title={rangeTitle(view, anchor, range.days, language)}
                timeZone={timeZoneLabel(language, now)}
                onPrevious={() => setView(view, shiftAnchor(view, anchor, narrow, -1))}
                onNext={() => setView(view, shiftAnchor(view, anchor, narrow, 1))}
                onToday={() => setView(view, startOfDay(new Date()))}
                onViewChange={nextView => setView(nextView, anchor)}
            />

            {isError && (
                <div className="mb-4 flex flex-wrap items-center justify-between gap-3 rounded-xl border border-red-200 bg-red-50 px-4 py-3" role="alert">
                    <p className="text-sm font-medium text-red-800">{t('schedule.loadError')}</p>
                    <button
                        type="button"
                        onClick={() => refetch()}
                        disabled={isFetching}
                        className="rounded-lg bg-red-700 px-3 py-1.5 text-sm font-medium text-white hover:bg-red-800 disabled:opacity-50"
                    >
                        {t('common.retry')}
                    </button>
                </div>
            )}

            {isEmpty && (
                <div className="mb-4 rounded-xl border border-slate-200 bg-white px-4 py-3 text-sm text-slate-600" role="status">
                    <p className="font-medium text-slate-800">{t('schedule.empty.title')}</p>
                    {isPast ? (
                        <p className="mt-1">{t('schedule.empty.past')}</p>
                    ) : (
                        <Link to="/courses" className="mt-1 inline-block font-medium text-indigo-700 hover:underline">
                            {t('schedule.empty.link')}
                        </Link>
                    )}
                </div>
            )}

            {isPending && !isError ? (
                <ScheduleSkeleton view={view} narrow={narrow} />
            ) : view === 'month' ? (
                <MonthView
                    days={range.days}
                    month={anchor.getMonth()}
                    today={startOfDay(now)}
                    sessionsByDay={sessionsByStartDay(visibleSessions)}
                    showTeaching={showTeaching}
                    onOpenSession={openSession}
                    onOpenDay={day => setView('week', day)}
                />
            ) : (
                <WeekView
                    days={range.days}
                    segments={weekSegments(visibleSessions, range.days)}
                    now={now}
                    showTeaching={showTeaching}
                    onOpenSession={openSession}
                />
            )}
        </PageContainer>
    )
}
