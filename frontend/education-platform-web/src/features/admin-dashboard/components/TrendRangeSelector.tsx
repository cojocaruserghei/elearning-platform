import { useTranslation } from 'react-i18next'

import { trendRanges, type TrendRange } from '../types'

interface TrendRangeSelectorProps {
    value: TrendRange
    onChange: (range: TrendRange) => void
}

export function TrendRangeSelector({ value, onChange }: TrendRangeSelectorProps) {
    const { t } = useTranslation()

    return (
        <div
            role="group"
            aria-label={t('adminDashboard.trend.range')}
            className="flex flex-wrap gap-1 rounded-lg bg-slate-100 p-1"
        >
            {trendRanges.map(range => (
                <button
                    key={range}
                    type="button"
                    aria-pressed={range === value}
                    onClick={() => onChange(range)}
                    className={`rounded-md px-3 py-1.5 text-sm font-medium ${
                        range === value ? 'bg-white text-slate-900 shadow-sm' : 'text-slate-600 hover:text-slate-900'
                    }`}
                >
                    {t(`adminDashboard.trend.ranges.${range}`)}
                </button>
            ))}
        </div>
    )
}
