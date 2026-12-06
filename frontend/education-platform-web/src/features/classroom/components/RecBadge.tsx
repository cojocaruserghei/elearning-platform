import { useTranslation } from 'react-i18next'

/** Shown while the session is recorded (017 FR-006); follows `RecordingStateChanged`. */
export function RecBadge({ isRecording }: { isRecording: boolean }) {
    const { t } = useTranslation()

    if (!isRecording) {
        return null
    }

    return (
        <span
            role="status"
            title={t('classroom.header.recordingHint')}
            className="inline-flex items-center gap-1 rounded-full bg-red-600 px-2 py-0.5 text-xs font-semibold text-white"
        >
            <span aria-hidden="true" className="size-2 animate-pulse rounded-full bg-white" />
            {t('classroom.header.rec')}
        </span>
    )
}
