import { useTranslation } from 'react-i18next'
import { Download, FileText, FileWarning, Image as ImageIcon, Loader2 } from 'lucide-react'

import { formatBytes } from '../../../lib/format-bytes'
import { useDownloadMaterial } from '../../materials/hooks/use-material-actions'
import type { SharedMaterialCard } from '../types'

interface AttachmentCardProps {
    courseId: string
    /** Null when the shared material was deleted since. */
    material: SharedMaterialCard | null
}

/** A shared document in the chat (017 contracts/classroom-ui.md "Attachment card"). */
export function AttachmentCard({ courseId, material }: AttachmentCardProps) {
    const { t, i18n } = useTranslation()
    const download = useDownloadMaterial(courseId)
    const box = 'mt-1 flex items-center gap-3 rounded-lg border border-slate-200 bg-white p-2 text-sm'

    if (!material) {
        return (
            <div className={`${box} text-slate-500`}>
                <FileWarning aria-hidden="true" className="size-5 shrink-0" />
                <span>{t('classroom.attachment.gone')}</span>
            </div>
        )
    }

    const Icon = material.contentType.startsWith('image/') ? ImageIcon : FileText

    return (
        <div className={box}>
            <Icon aria-hidden="true" className="size-5 shrink-0 text-slate-500" />
            <div className="min-w-0 flex-1">
                <p className="truncate font-medium text-slate-900" title={material.fileName}>{material.fileName}</p>
                <p className="text-xs text-slate-500">{formatBytes(material.sizeBytes, i18n.language)}</p>
            </div>

            {material.scanStatus === 'Pending' && (
                <span className="inline-flex items-center gap-1 text-xs text-slate-600">
                    <Loader2 aria-hidden="true" className="size-3 animate-spin" />
                    {t('classroom.attachment.checking')}
                </span>
            )}

            {material.scanStatus === 'Infected' && (
                <span className="text-xs font-medium text-red-700">{t('classroom.attachment.rejected')}</span>
            )}

            {material.scanStatus === 'Clean' && (
                <button
                    type="button"
                    onClick={() => download.mutate(material.id)}
                    disabled={download.isPending}
                    aria-label={t('classroom.attachment.downloadFile', { name: material.fileName })}
                    className="inline-flex items-center gap-1 rounded-md px-2 py-1 text-xs font-medium text-blue-700 hover:bg-blue-50 disabled:opacity-60"
                >
                    <Download aria-hidden="true" className="size-4" />
                    {t('classroom.attachment.download')}
                </button>
            )}

            {download.isError && <span role="alert" className="text-xs text-red-700">{t('classroom.attachment.downloadFailed')}</span>}
        </div>
    )
}
