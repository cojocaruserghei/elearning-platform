import { Download, File, FileImage, FileSpreadsheet, FileText, LoaderCircle, Presentation, Trash2 } from 'lucide-react'
import { useTranslation } from 'react-i18next'

import { formatDate } from '../../../lib/date-time'
import { formatBytes } from '../../../lib/format-bytes'
import { fileExtension } from '../file-rules'
import type { Material } from '../types'

function FileIcon({ fileName }: { fileName: string }) {
    const extension = fileExtension(fileName)
    const className = 'size-8 shrink-0 text-slate-400'

    switch (extension) {
        case 'pdf':
        case 'doc':
        case 'docx':
            return <FileText aria-hidden="true" className={className} />
        case 'xls':
        case 'xlsx':
            return <FileSpreadsheet aria-hidden="true" className={className} />
        case 'ppt':
        case 'pptx':
            return <Presentation aria-hidden="true" className={className} />
        case 'png':
        case 'jpg':
        case 'jpeg':
        case 'gif':
        case 'webp':
            return <FileImage aria-hidden="true" className={className} />
        default:
            return <File aria-hidden="true" className={className} />
    }
}

interface MaterialRowProps {
    material: Material
    /** Staff see the scan status and Delete. */
    staff: boolean
    canDelete: boolean
    downloading: boolean
    downloadFailed: boolean
    onDownload: () => void
    onDelete?: () => void
}

/** One material (contract, Materials staff item 5). Names are rendered as text, never as HTML. */
export function MaterialRow({ material, staff, canDelete, downloading, downloadFailed, onDownload, onDelete }: MaterialRowProps) {
    const { t, i18n } = useTranslation()
    const name = material.title ?? material.fileName

    return (
        <li className="flex flex-wrap items-center gap-3 px-4 py-3 sm:flex-nowrap">
            <FileIcon fileName={material.fileName} />
            <div className="min-w-0 flex-1">
                <p className="truncate font-medium text-slate-900" title={name}>{name}</p>
                {material.title && <p className="truncate text-xs text-slate-500" title={material.fileName}>{material.fileName}</p>}
                {material.description && <p className="mt-0.5 text-sm break-words text-slate-600">{material.description}</p>}
                <p className="mt-0.5 text-xs text-slate-500">
                    {formatBytes(material.sizeBytes, i18n.language)} · {t('materials.uploadedOn', { date: formatDate(material.uploadedAt, i18n.language) })}
                </p>
                {staff && material.scanStatus === 'Infected' && (
                    <p className="mt-1 text-xs font-medium text-red-700">{t('materials.status.rejected')}</p>
                )}
                {downloadFailed && (
                    <p role="alert" className="mt-1 text-xs text-red-600">
                        {t('materials.downloadError')}
                        <button type="button" onClick={onDownload} className="ml-2 font-medium underline">
                            {t('common.retry')}
                        </button>
                    </p>
                )}
            </div>
            <div className="flex shrink-0 items-center gap-2">
                {staff && material.scanStatus === 'Pending' && (
                    <span className="inline-flex items-center gap-1 rounded-full bg-amber-50 px-2.5 py-0.5 text-xs font-medium text-amber-800">
                        <LoaderCircle aria-hidden="true" className="size-3 animate-spin" />
                        {t('materials.status.pending')}
                    </span>
                )}
                {staff && material.scanStatus === 'Infected' && (
                    <span className="rounded-full bg-red-50 px-2.5 py-0.5 text-xs font-medium text-red-700">
                        {t('materials.status.rejectedBadge')}
                    </span>
                )}
                {material.scanStatus === 'Clean' && (
                    <button
                        type="button"
                        onClick={onDownload}
                        disabled={downloading}
                        className="inline-flex items-center gap-1.5 rounded-lg border border-slate-300 px-3 py-1.5 text-xs font-medium text-slate-700 hover:bg-slate-50 disabled:opacity-60"
                    >
                        {downloading
                            ? <LoaderCircle aria-hidden="true" className="size-3.5 animate-spin" />
                            : <Download aria-hidden="true" className="size-3.5" />}
                        {t('materials.download')}
                        <span className="sr-only">: {name}</span>
                    </button>
                )}
                {staff && canDelete && onDelete && (
                    <button
                        type="button"
                        onClick={onDelete}
                        className="inline-flex items-center gap-1.5 rounded-lg border border-red-200 px-3 py-1.5 text-xs font-medium text-red-600 hover:bg-red-50"
                    >
                        <Trash2 aria-hidden="true" className="size-3.5" />
                        {t('materials.delete')}
                        <span className="sr-only">: {name}</span>
                    </button>
                )}
            </div>
        </li>
    )
}
