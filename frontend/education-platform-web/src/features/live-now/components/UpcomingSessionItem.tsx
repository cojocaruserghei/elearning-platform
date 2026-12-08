import { Play } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'

import { canStart, durationLabel, formatHours } from '../day-groups'
import type { LiveNowUpcomingItem } from '../types'
import { TeachingBadge } from './LiveNowSection'

interface UpcomingSessionItemProps {
    item: LiveNowUpcomingItem
    now: number
    isStarting: boolean
    onStart: (item: LiveNowUpcomingItem) => void
}

/** One upcoming session: hours, duration, titles and, for its teacher inside the window, Start (018 FR-006, FR-008). */
export function UpcomingSessionItem({ item, now, isStarting, onStart }: UpcomingSessionItemProps) {
    const { t, i18n } = useTranslation()
    const duration = durationLabel(item.startsAt, item.endsAt)

    return (
        <li className="flex flex-col gap-3 p-4 sm:flex-row sm:items-center sm:justify-between">
            <div className="flex min-w-0 gap-4">
                <div className="w-32 shrink-0">
                    <p className="font-medium tabular-nums text-slate-900">{formatHours(item.startsAt, item.endsAt, i18n.language)}</p>
                    <p className="text-sm text-slate-500">{t(duration.key, duration.values)}</p>
                </div>
                <div className="min-w-0 space-y-1">
                    <p className="truncate font-medium text-slate-900">{item.sessionTitle}</p>
                    <p className="flex flex-wrap items-center gap-2 text-sm text-slate-600">
                        <Link to={`/courses/${item.courseId}`} className="truncate hover:underline">
                            {item.courseTitle}
                        </Link>
                        {item.isTeaching && <TeachingBadge />}
                    </p>
                </div>
            </div>

            {canStart(item, now) && (
                <button
                    type="button"
                    onClick={() => onStart(item)}
                    disabled={isStarting}
                    className="inline-flex shrink-0 items-center justify-center gap-1.5 rounded-lg bg-emerald-600 px-4 py-2 text-sm font-medium text-white hover:bg-emerald-700 disabled:opacity-50"
                >
                    <Play aria-hidden="true" className="size-4" />
                    {isStarting ? t('liveNow.upcoming.starting') : t('liveNow.upcoming.start')}
                    <span className="sr-only">: {item.sessionTitle}</span>
                </button>
            )}
        </li>
    )
}
