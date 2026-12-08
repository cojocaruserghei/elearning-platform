import { ChevronRight, Download, LoaderCircle, PlayCircle } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'

import { formatBytes } from '../../../../lib/format-bytes'
import { useDownloadMaterial } from '../../../materials/hooks/use-material-actions'
import { useMaterials } from '../../../materials/hooks/use-materials'
import { useCourseRecordings } from '../../../recordings/hooks/use-recordings'
import { formatDuration } from '../../../recordings/replay'
import { quickAccess } from '../../enrolled-course'

const entryClass = 'flex w-full items-center justify-between gap-3 rounded-lg border border-slate-200 p-3 text-left ' +
    'hover:border-blue-300 hover:bg-blue-50 focus-visible:outline-2 focus-visible:outline-blue-600 disabled:opacity-60'

/**
 * The newest Ready recording and the most recently added material, one click each (021 FR-014, research R5).
 * An entry whose part is empty, loading or failed is left out; the card is hidden when both are.
 */
export function QuickAccessCard({ courseId }: { courseId: string }) {
    const { t, i18n } = useTranslation()
    const recordings = useCourseRecordings(courseId)
    const materials = useMaterials(courseId)
    const download = useDownloadMaterial(courseId)

    const { latestRecording, latestMaterial, materialType } = quickAccess(
        recordings.isError ? undefined : recordings.data?.recordings,
        materials.isError ? undefined : materials.data?.materials,
    )

    if (!latestRecording && !latestMaterial) {
        return null
    }

    const materialName = latestMaterial ? latestMaterial.title ?? latestMaterial.fileName : ''
    const downloading = latestMaterial !== null && download.isPending && download.variables === latestMaterial.id
    const downloadFailed = latestMaterial !== null && download.isError && download.variables === latestMaterial.id

    return (
        <section aria-labelledby="quick-access-heading" className="space-y-3 rounded-xl border border-slate-200 bg-white p-5 shadow-sm">
            <h3 id="quick-access-heading" className="text-base font-semibold text-slate-900">{t('courses.enrolled.quickAccess.title')}</h3>

            {latestRecording && (
                <Link to={`/recordings/${latestRecording.id}`} className={entryClass}>
                    <span className="flex min-w-0 items-center gap-3">
                        <PlayCircle aria-hidden="true" className="size-6 shrink-0 text-blue-700" />
                        <span className="min-w-0">
                            <span className="block text-sm font-medium text-slate-900">{t('courses.enrolled.quickAccess.latestRecording')}</span>
                            <span className="block truncate text-xs text-slate-500 tabular-nums" title={latestRecording.sessionTitle}>
                                {latestRecording.sessionTitle}
                                {latestRecording.durationSeconds !== null && ` · ${formatDuration(latestRecording.durationSeconds)}`}
                            </span>
                        </span>
                    </span>
                    <ChevronRight aria-hidden="true" className="size-4 shrink-0 text-slate-400" />
                </Link>
            )}

            {latestMaterial && (
                <div>
                    <button
                        type="button"
                        onClick={() => download.mutate(latestMaterial.id)}
                        disabled={downloading}
                        className={entryClass}
                    >
                        <span className="flex min-w-0 items-center gap-3">
                            {downloading
                                ? <LoaderCircle aria-hidden="true" className="size-6 shrink-0 animate-spin text-slate-500" />
                                : <Download aria-hidden="true" className="size-6 shrink-0 text-slate-500" />}
                            <span className="min-w-0">
                                <span className="block truncate text-sm font-medium text-slate-900" title={materialName}>
                                    {t('courses.enrolled.quickAccess.downloadMaterial', { name: materialName })}
                                </span>
                                <span className="block text-xs text-slate-500 tabular-nums">
                                    {[materialType, formatBytes(latestMaterial.sizeBytes, i18n.language)].filter(Boolean).join(' · ')}
                                </span>
                            </span>
                        </span>
                        <ChevronRight aria-hidden="true" className="size-4 shrink-0 text-slate-400" />
                    </button>
                    {downloadFailed && (
                        <p role="alert" className="mt-1 text-xs text-red-600">{t('materials.downloadError')}</p>
                    )}
                </div>
            )}
        </section>
    )
}
