import { useTranslation } from 'react-i18next'

import type { CourseStatus } from '../../courses/types'
import { useMaterials } from '../hooks/use-materials'
import { useUploadQueue } from '../hooks/use-upload-queue'
import { MaterialsList } from './MaterialsList'
import { StorageUsageBar } from './StorageUsageBar'
import { UploadDropZone } from './UploadDropZone'
import { UploadQueue } from './UploadQueue'

interface MaterialsTabProps {
    courseId: string
    courseStatus: CourseStatus
}

/** The owner's and Admin's Materials tab (012 US1, US3; contracts/course-content-ui.md). */
export function MaterialsTab({ courseId, courseStatus }: MaterialsTabProps) {
    const { t } = useTranslation()
    const { data, isLoading, isError, refetch } = useMaterials(courseId)
    const queue = useUploadQueue(courseId)
    const archived = courseStatus === 'Archived'

    if (isLoading) {
        return (
            <div className="space-y-2" aria-busy="true" aria-label={t('common.loading')}>
                {[0, 1, 2].map(index => <div key={index} className="h-14 animate-pulse rounded-lg bg-slate-100" />)}
            </div>
        )
    }

    if (isError || !data) {
        return (
            <div className="rounded-lg border border-red-200 bg-red-50 p-4 text-sm text-red-700">
                {t('materials.loadError')}
                <button type="button" onClick={() => refetch()} className="ml-3 font-medium underline">
                    {t('common.retry')}
                </button>
            </div>
        )
    }

    const remaining = data.usage ? Math.max(0, data.usage.quotaBytes - data.usage.usedBytes) : null

    return (
        <div className="space-y-4">
            {data.usage && <StorageUsageBar usage={data.usage} />}

            {archived && (
                <p className="rounded-lg border border-slate-200 bg-slate-50 p-3 text-sm text-slate-600">
                    {t('materials.archivedNotice')}
                </p>
            )}

            <UploadDropZone onFiles={queue.addFiles} remainingBytes={remaining} disabled={archived} />
            <UploadQueue items={queue.items} onCancel={queue.cancel} />

            {data.materials.length === 0
                ? (
                    <p className="rounded-lg border border-dashed border-slate-300 p-6 text-center text-sm text-slate-500">
                        {t('materials.empty')}
                    </p>
                )
                : <MaterialsList courseId={courseId} materials={data.materials} staff canDelete={!archived} />}
        </div>
    )
}
