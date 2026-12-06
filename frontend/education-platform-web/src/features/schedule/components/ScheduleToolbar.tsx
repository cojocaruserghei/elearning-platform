import { useTranslation } from 'react-i18next'

import type { ScheduleView } from '../types'

interface ScheduleToolbarProps {
    view: ScheduleView
    narrow: boolean
    title: string
    timeZone: string
    onPrevious: () => void
    onNext: () => void
    onToday: () => void
    onViewChange: (view: ScheduleView) => void
}

const buttonClass = 'rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 focus:outline-none focus-visible:ring-2 focus-visible:ring-indigo-500'

/** Previous, Today, Next, the title, the time zone and the Month / Week switch (contracts/schedule-page.md). */
export function ScheduleToolbar({
    view,
    narrow,
    title,
    timeZone,
    onPrevious,
    onNext,
    onToday,
    onViewChange,
}: ScheduleToolbarProps) {
    const { t } = useTranslation()
    const step = view === 'month' ? 'Month' : narrow ? 'Day' : 'Week'

    return (
        <div className="mb-4 flex flex-col gap-3 md:flex-row md:items-center md:justify-between">
            <div className="flex flex-wrap items-center gap-2">
                <button type="button" onClick={onPrevious} aria-label={t(`schedule.nav.previous${step}`)} className={buttonClass}>
                    <span aria-hidden="true">‹</span>
                </button>
                <button type="button" onClick={onToday} className={buttonClass}>
                    {t('schedule.nav.today')}
                </button>
                <button type="button" onClick={onNext} aria-label={t(`schedule.nav.next${step}`)} className={buttonClass}>
                    <span aria-hidden="true">›</span>
                </button>
                <div className="ml-1">
                    <h2 className="text-lg font-semibold text-slate-900" aria-live="polite">{title}</h2>
                    <p className="text-xs text-slate-500">{t('schedule.timeZone', { zone: timeZone })}</p>
                </div>
            </div>

            <div className="inline-flex self-start rounded-lg border border-slate-300 bg-white p-0.5" role="group">
                {(['month', 'week'] as const).map(option => (
                    <button
                        key={option}
                        type="button"
                        aria-pressed={view === option}
                        onClick={() => onViewChange(option)}
                        className={`rounded-md px-3 py-1.5 text-sm font-medium focus:outline-none focus-visible:ring-2 focus-visible:ring-indigo-500 ${view === option ? 'bg-indigo-600 text-white' : 'text-slate-700 hover:bg-slate-50'}`}
                    >
                        {t(`schedule.views.${option}`)}
                    </button>
                ))}
            </div>
        </div>
    )
}
