import { X } from 'lucide-react'
import { useTranslation } from 'react-i18next'

import { formatBytes } from '../../../lib/format-bytes'
import type { UploadItem } from '../hooks/use-upload-queue'
import type { UploadError } from '../types'

interface UploadQueueProps {
    items: UploadItem[]
    onCancel: (id: string) => void
}

/** One row per file, with its own progress, Cancel and error (contract, Materials staff item 4). */
export function UploadQueue({ items, onCancel }: UploadQueueProps) {
    const { t, i18n } = useTranslation()

    if (items.length === 0) {
        return null
    }

    const errorText = (error: UploadError) => error.key === 'quota'
        ? t('materials.errors.quota', { remaining: formatBytes(error.remainingBytes ?? 0, i18n.language) })
        : t(`materials.errors.${error.key}`)

    return (
        <ul aria-label={t('materials.queue.label')} className="divide-y divide-slate-100 rounded-xl border border-slate-200 bg-white">
            {items.map(item => {
                const percent = Math.round(item.progress * 100)

                return (
                    <li key={item.id} className="flex items-center gap-3 px-4 py-3 text-sm">
                        <div className="min-w-0 flex-1 space-y-1">
                            <div className="flex items-baseline justify-between gap-3">
                                <span className="truncate font-medium text-slate-900">{item.name}</span>
                                <span className="shrink-0 text-xs text-slate-500">{formatBytes(item.size, i18n.language)}</span>
                            </div>
                            {item.status === 'error' && item.error
                                ? <p role="alert" className="text-xs text-red-600">{errorText(item.error)}</p>
                                : (
                                    <div className="flex items-center gap-2">
                                        <div
                                            role="progressbar"
                                            aria-label={t('materials.queue.progress', { name: item.name })}
                                            aria-valuemin={0}
                                            aria-valuemax={100}
                                            aria-valuenow={percent}
                                            className="h-1.5 flex-1 overflow-hidden rounded-full bg-slate-100"
                                        >
                                            <div className="h-full rounded-full bg-blue-600 transition-[width]" style={{ width: `${percent}%` }} />
                                        </div>
                                        <span className="w-16 shrink-0 text-right text-xs text-slate-500">
                                            {item.status === 'waiting' ? t('materials.queue.waiting') : `${percent}%`}
                                        </span>
                                    </div>
                                )}
                        </div>
                        <button
                            type="button"
                            onClick={() => onCancel(item.id)}
                            className="rounded-md p-1.5 text-slate-400 hover:bg-slate-100 hover:text-slate-700"
                        >
                            <X aria-hidden="true" className="size-4" />
                            <span className="sr-only">
                                {item.status === 'error' ? t('materials.queue.dismiss') : t('common.cancel')}: {item.name}
                            </span>
                        </button>
                    </li>
                )
            })}
        </ul>
    )
}
