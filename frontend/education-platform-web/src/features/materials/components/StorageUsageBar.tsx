import { useTranslation } from 'react-i18next'

import { formatBytes } from '../../../lib/format-bytes'
import type { MaterialUsage } from '../types'

/** "120 MB of 1 GB used" (contract, Materials staff item 1). */
export function StorageUsageBar({ usage }: { usage: MaterialUsage }) {
    const { t, i18n } = useTranslation()
    const percent = usage.quotaBytes > 0 ? Math.min(100, Math.round((usage.usedBytes / usage.quotaBytes) * 100)) : 0
    const text = t('materials.usage', {
        used: formatBytes(usage.usedBytes, i18n.language),
        quota: formatBytes(usage.quotaBytes, i18n.language),
    })

    return (
        <div className="space-y-1.5">
            <div className="flex justify-between text-sm">
                <span id="materials-usage-label" className="font-medium text-slate-700">{t('materials.usageLabel')}</span>
                <span className="text-slate-500">{text}</span>
            </div>
            <div
                role="progressbar"
                aria-labelledby="materials-usage-label"
                aria-valuemin={0}
                aria-valuemax={100}
                aria-valuenow={percent}
                aria-valuetext={text}
                className="h-2 overflow-hidden rounded-full bg-slate-100"
            >
                <div
                    className={`h-full rounded-full ${percent >= 90 ? 'bg-amber-500' : 'bg-blue-600'}`}
                    style={{ width: `${percent}%` }}
                />
            </div>
        </div>
    )
}
