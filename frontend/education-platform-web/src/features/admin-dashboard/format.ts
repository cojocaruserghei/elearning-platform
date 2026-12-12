import type { TFunction } from 'i18next'

import type { TrendRange } from './types'

export function formatCount(value: number, language: string): string {
    return new Intl.NumberFormat(language).format(value)
}

/** A share of a total: "33.3%". */
export function formatShare(part: number, total: number, language: string): string {
    return new Intl.NumberFormat(language, { style: 'percent', maximumFractionDigits: 1 })
        .format(total > 0 ? part / total : 0)
}

/** "12 h 30 min", to the nearest minute. Hours have no upper limit, so days never appear. */
export function formatDuration(seconds: number, language: string, t: TFunction): string {
    const totalMinutes = Math.round(Math.max(0, seconds) / 60)

    return t('adminDashboard.duration', {
        hours: formatCount(Math.floor(totalMinutes / 60), language),
        minutes: totalMinutes % 60,
    })
}

// The API sends a plain date in the Admin's time zone. Reading and writing it as UTC keeps that day.
function formatPlainDate(date: string, language: string, options: Intl.DateTimeFormatOptions): string {
    return new Intl.DateTimeFormat(language, { ...options, timeZone: 'UTC' }).format(new Date(`${date}T00:00:00Z`))
}

/** The full name of a period: a day, "Week of ..." its Monday, or a month. */
export function formatPeriodLabel(periodStart: string, range: TrendRange, language: string, t: TFunction): string {
    if (range === 'Last12Months') {
        return formatPlainDate(periodStart, language, { month: 'long', year: 'numeric' })
    }

    const date = formatPlainDate(periodStart, language, { dateStyle: 'medium' })

    return range === 'Last12Weeks' ? t('adminDashboard.trend.weekOf', { date }) : date
}

/** A short name for the chart's axis. */
export function formatPeriodTick(periodStart: string, range: TrendRange, language: string): string {
    return formatPlainDate(periodStart, language, range === 'Last12Months'
        ? { month: 'short', year: 'numeric' }
        : { month: 'short', day: 'numeric' })
}

export function formatLoadedAt(iso: string, language: string): string {
    return new Intl.DateTimeFormat(language, { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(iso))
}
