import { useTranslation } from 'react-i18next'

import type { RecordingStatus } from '../types'

const styles: Record<RecordingStatus, string> = {
    Recording: 'bg-red-50 text-red-700 ring-red-200',
    Processing: 'bg-blue-50 text-blue-800 ring-blue-200',
    Ready: 'bg-emerald-50 text-emerald-800 ring-emerald-200',
    Failed: 'bg-slate-100 text-slate-600 ring-slate-200',
}

export function RecordingStatusBadge({ status }: { status: RecordingStatus }) {
    const { t } = useTranslation()

    return (
        <span className={`inline-flex shrink-0 items-center rounded-full px-2.5 py-0.5 text-xs font-medium ring-1 ring-inset ${styles[status]}`}>
            {t(`recordings.badge.${status.toLowerCase()}`)}
        </span>
    )
}
