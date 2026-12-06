import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'

import { formatSessionTime } from '../../../lib/date-time'
import { formatDuration } from '../replay'
import type { RecordingListItem } from '../types'
import { RecordingStatusBadge } from './RecordingStatusBadge'

/** One recording: session title, date, duration and status; Ready rows link to the player. */
export function RecordingRow({ recording, actions }: { recording: RecordingListItem; actions?: ReactNode }) {
    const { t, i18n } = useTranslation()
    const ready = recording.status === 'Ready'

    return (
        <li className="flex flex-wrap items-center justify-between gap-3 px-4 py-3">
            <div className="min-w-0 space-y-0.5">
                {ready
                    ? (
                        <Link to={`/recordings/${recording.id}`} className="font-medium break-words text-blue-700 hover:underline">
                            {recording.sessionTitle}
                        </Link>
                    )
                    : <p className="font-medium break-words text-slate-900">{recording.sessionTitle}</p>}
                <p className="text-sm text-slate-500">
                    {formatSessionTime(recording.startedAt, i18n.language)}
                    {recording.durationSeconds !== null && ` · ${t('recordings.duration', { duration: formatDuration(recording.durationSeconds) })}`}
                </p>
                {recording.status !== 'Ready' && (
                    <p className="text-sm text-slate-500">{t(`recordings.status.${recording.status.toLowerCase()}`)}</p>
                )}
            </div>
            <div className="flex items-center gap-3">
                <RecordingStatusBadge status={recording.status} />
                {ready && (
                    <Link
                        to={`/recordings/${recording.id}`}
                        className="rounded-lg border border-slate-300 px-3 py-1.5 text-sm font-medium text-slate-700 hover:bg-slate-50"
                        aria-label={`${t('recordings.watch')}: ${recording.sessionTitle}`}
                    >
                        {t('recordings.watch')}
                    </Link>
                )}
                {actions}
            </div>
        </li>
    )
}
