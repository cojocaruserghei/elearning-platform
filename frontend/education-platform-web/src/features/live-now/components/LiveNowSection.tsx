import { Radio, Video } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'

import { runningTimeLabel } from '../../live-classes/running-time'
import { classroomPath } from '../../schedule/classroom-link'
import type { LiveNowLiveItem } from '../types'

interface LiveNowSectionProps {
    items: LiveNowLiveItem[] | undefined
    isPending: boolean
    now: number
}

export function TeachingBadge() {
    const { t } = useTranslation()

    return (
        <span className="rounded-full bg-indigo-50 px-2 py-0.5 text-xs font-medium text-indigo-700">
            {t('liveNow.teaching')}
        </span>
    )
}

/** The caller's live sessions with Join (018 US1, US3; FR-002–FR-004). */
export function LiveNowSection({ items, isPending, now }: LiveNowSectionProps) {
    const { t, i18n } = useTranslation()

    return (
        <section aria-labelledby="live-now-live-title" className="space-y-3">
            <h2 id="live-now-live-title" className="flex items-center gap-2 text-lg font-semibold text-slate-900">
                <Radio aria-hidden="true" className="size-5 text-red-600" />
                {t('liveNow.live.title')}
            </h2>

            {isPending && (
                <div className="animate-pulse space-y-2 rounded-xl border border-slate-200 bg-white p-4" aria-busy="true" aria-label={t('common.loading')} data-testid="live-now-live-skeleton">
                    <div className="h-4 w-1/3 rounded bg-slate-200" />
                    <div className="h-3 w-1/2 rounded bg-slate-100" />
                </div>
            )}

            {items && items.length === 0 && (
                <div className="rounded-xl border border-slate-200 bg-white p-6 text-center text-slate-500">
                    {t('liveNow.live.empty')}
                </div>
            )}

            {items && items.length > 0 && (
                <ul className="divide-y divide-slate-100 rounded-xl border border-red-200 bg-white">
                    {items.map(item => {
                        const running = runningTimeLabel(item.startedAt, now)
                        const startedAt = new Date(item.startedAt)
                            .toLocaleTimeString(i18n.language, { hour: '2-digit', minute: '2-digit' })

                        return (
                            <li key={item.sessionId} className="flex flex-col gap-3 p-4 sm:flex-row sm:items-center sm:justify-between">
                                <div className="min-w-0 space-y-1">
                                    <p className="flex flex-wrap items-center gap-2 font-medium text-slate-900">
                                        <Link to={`/courses/${item.courseId}`} className="truncate hover:underline">
                                            {item.courseTitle}
                                        </Link>
                                        {item.isTeaching && <TeachingBadge />}
                                    </p>
                                    <p className="truncate text-sm text-slate-700">{item.sessionTitle}</p>
                                    <p className="text-sm text-slate-500">
                                        {t('liveNow.live.startedAt', { time: startedAt })}
                                        {' · '}
                                        <span className="inline-flex items-center gap-1 font-medium text-red-700">
                                            <span aria-hidden="true" className="size-2 rounded-full bg-red-600" />
                                            {t(running.key, running.values)}
                                        </span>
                                    </p>
                                </div>

                                <Link
                                    to={classroomPath(item.liveClassroomId)}
                                    className="inline-flex shrink-0 items-center justify-center gap-1.5 rounded-lg bg-red-600 px-4 py-2 text-sm font-medium text-white hover:bg-red-700"
                                >
                                    <Video aria-hidden="true" className="size-4" />
                                    {t('liveNow.live.join')}
                                    <span className="sr-only">: {item.sessionTitle}</span>
                                </Link>
                            </li>
                        )
                    })}
                </ul>
            )}
        </section>
    )
}
