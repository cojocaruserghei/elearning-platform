import { useCallback, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useParams, useSearchParams } from 'react-router-dom'

import { ApiError } from '../lib/api-client'
import { formatSessionTime } from '../lib/date-time'
import { parseStartTime } from '../features/questions/recording-time'
import { recordingsApi } from '../features/recordings/api/recordings-api'
import { RecordingPlayer } from '../features/recordings/components/RecordingPlayer'
import { RecordingStatusBadge } from '../features/recordings/components/RecordingStatusBadge'
import { ReplayChat } from '../features/recordings/components/ReplayChat'
import { useRecording, useRecordingChat, useRecordingPlayback } from '../features/recordings/hooks/use-recordings'
import { formatDuration } from '../features/recordings/replay'

/** `/recordings/:recordingId` (spec 013 US2, contracts/recordings-ui.md "Player page"); `?t=` starts there (029). */
export default function RecordingPage() {
    const { t, i18n } = useTranslation()
    const { recordingId = '' } = useParams()
    const [searchParams] = useSearchParams()
    const recording = useRecording(recordingId)
    const ready = recording.data?.status === 'Ready'
    const playback = useRecordingPlayback(recordingId, ready)
    const chat = useRecordingChat(recordingId, ready)
    const [currentTime, setCurrentTime] = useState(0)
    const refreshPlayback = useCallback(() => recordingsApi.getPlayback(recordingId), [recordingId])

    if (recording.isLoading) {
        return <div className="mx-auto h-96 max-w-6xl animate-pulse rounded-xl bg-slate-100" aria-busy="true" aria-label={t('common.loading')} />
    }

    if (recording.error instanceof ApiError && recording.error.status === 404) {
        return <Message text={t('recordings.player.notFound')} />
    }

    if (!recording.data) {
        return <Message text={t('recordings.player.loadError')} onRetry={() => recording.refetch()} />
    }

    const item = recording.data

    return (
        <div className="mx-auto max-w-6xl space-y-4">
            <div className="space-y-1">
                <Link to={`/courses/${item.courseId}?tab=recordings`} className="text-sm text-slate-500 hover:text-slate-700">
                    ← {t('recordings.player.backToCourse', { course: item.courseTitle })}
                </Link>
                <div className="flex flex-wrap items-center gap-3">
                    <h2 className="text-2xl font-semibold tracking-tight break-words text-slate-900">{item.sessionTitle}</h2>
                    <RecordingStatusBadge status={item.status} />
                </div>
                <p className="text-sm text-slate-500">
                    {formatSessionTime(item.startedAt, i18n.language)}
                    {item.durationSeconds !== null && ` · ${t('recordings.duration', { duration: formatDuration(item.durationSeconds) })}`}
                </p>
            </div>

            {item.status === 'Failed' && <Message text={t('recordings.player.failed')} />}
            {(item.status === 'Recording' || item.status === 'Processing') && (
                <Message text={t(`recordings.status.${item.status.toLowerCase()}`)} />
            )}

            {ready && (
                <div className="grid gap-4 lg:grid-cols-[minmax(0,1fr)_20rem]">
                    <div>
                        {playback.data && (
                            <RecordingPlayer
                                playback={playback.data}
                                refreshPlayback={refreshPlayback}
                                onTimeUpdate={setCurrentTime}
                                label={t('recordings.player.videoLabel', { session: item.sessionTitle })}
                                startAt={parseStartTime(searchParams.get('t'), item.durationSeconds)}
                            />
                        )}
                        {playback.isLoading && <div className="aspect-video animate-pulse rounded-xl bg-slate-200" aria-busy="true" />}
                        {playback.isError && <Message text={t('recordings.player.loadError')} onRetry={() => playback.refetch()} />}
                    </div>
                    {chat.data && <ReplayChat messages={chat.data.messages} currentTime={currentTime} />}
                </div>
            )}
        </div>
    )
}

function Message({ text, onRetry }: { text: string; onRetry?: () => void }) {
    const { t } = useTranslation()

    return (
        <div className="mx-auto max-w-6xl rounded-xl border border-slate-200 bg-white p-6 text-center">
            <p className="text-slate-700">{text}</p>
            {onRetry && (
                <button type="button" onClick={onRetry} className="mt-3 text-sm font-medium text-blue-700 underline">
                    {t('common.retry')}
                </button>
            )}
        </div>
    )
}
