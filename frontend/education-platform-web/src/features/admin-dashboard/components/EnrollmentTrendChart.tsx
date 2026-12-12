import { useState, type KeyboardEvent } from 'react'
import { useTranslation } from 'react-i18next'

import { trendColors } from '../chart-colors'
import { axisTicks } from '../chart-scale'
import { formatCount, formatPeriodLabel, formatPeriodTick } from '../format'
import { useElementWidth } from '../hooks/use-element-width'
import type { EnrollmentTrend, TrendPeriod } from '../types'
import { ChartWithTable } from './ChartWithTable'

const HEIGHT = 280
const MARGIN = { top: 12, right: 24, bottom: 30 }
const MARKER = 4
/** Closer together than this, only the point in focus gets its markers. */
const MARKER_SPACING = 18
const TOOLTIP_GAP = 12

const series = [
    { key: 'enrollments', dash: undefined },
    { key: 'registrations', dash: '6 4' },
] as const

type SeriesKey = (typeof series)[number]['key']

/** A circle for enrollments and a square for registrations, so the shape tells them apart too. */
function Marker({ series: key, x, y }: { series: SeriesKey, x: number, y: number }) {
    const style = { fill: trendColors[key], stroke: 'white', strokeWidth: 2 }

    return key === 'enrollments'
        ? <circle cx={x} cy={y} r={MARKER + 1} {...style} />
        : <rect x={x - MARKER} y={y - MARKER} width={2 * MARKER} height={2 * MARKER} {...style} />
}

function LineKey({ series: key, dash }: { series: SeriesKey, dash: string | undefined }) {
    return (
        <svg width={28} height={12} aria-hidden="true" className="shrink-0">
            <line x1={0} x2={28} y1={6} y2={6} stroke={trendColors[key]} strokeWidth={2} strokeDasharray={dash} />
            <Marker series={key} x={14} y={6} />
        </svg>
    )
}

/** Enrollments and student registrations per day, week or month (028 FR-010). */
export function EnrollmentTrendChart({ trend }: { trend: EnrollmentTrend }) {
    const { t, i18n } = useTranslation()
    const language = i18n.language
    const title = t('adminDashboard.trend.title')

    return (
        <ChartWithTable
            title={title}
            columns={[
                t('adminDashboard.columns.period'),
                ...series.map(({ key }) => t(`adminDashboard.trend.${key}`)),
            ]}
            rows={trend.periods.map(period => [
                formatPeriodLabel(period.periodStart, trend.range, language, t),
                ...series.map(({ key }) => formatCount(period[key], language)),
            ])}
        >
            <ul className="mb-4 flex flex-wrap gap-x-6 gap-y-2 text-sm text-slate-700">
                {series.map(({ key, dash }) => (
                    <li key={key} className="flex items-center gap-2">
                        <LineKey series={key} dash={dash} />
                        {t(`adminDashboard.trend.${key}`)}
                        <span className="font-semibold text-slate-900">{formatCount(trend.totals[key], language)}</span>
                    </li>
                ))}
            </ul>
            {/* A new range starts without a selected point. */}
            <TrendPlot key={trend.range} title={title} trend={trend} />
        </ChartWithTable>
    )
}

function TrendPlot({ title, trend: { periods, range } }: { title: string, trend: EnrollmentTrend }) {
    const { t, i18n } = useTranslation()
    const { ref, width } = useElementWidth(900)
    const [active, setActive] = useState<number | null>(null)
    // Only one point is in the tab order; the arrow keys move between points.
    const [tabStop, setTabStop] = useState(periods.length - 1)
    const language = i18n.language

    const ticks = axisTicks(Math.max(...periods.flatMap(period => series.map(({ key }) => period[key]))))
    const top = ticks[ticks.length - 1]!
    const tickFormat = new Intl.NumberFormat(language, top >= 10_000 ? { notation: 'compact' } : {})
    const tickLabels = ticks.map(tick => tickFormat.format(tick))

    const left = 14 + 8 * Math.max(...tickLabels.map(label => label.length))
    const plotWidth = Math.max(1, width - left - MARGIN.right)
    const plotHeight = HEIGHT - MARGIN.top - MARGIN.bottom
    const step = plotWidth / periods.length
    const x = (index: number) => left + (index + 0.5) * step
    const y = (value: number) => MARGIN.top + plotHeight * (1 - value / top)

    const labelEvery = Math.ceil((range === 'Last12Months' ? 92 : 64) / step)
    const showMarkers = step >= MARKER_SPACING
    const activePeriod = active === null ? undefined : periods[active]

    const pointLabel = (period: TrendPeriod) => [
        formatPeriodLabel(period.periodStart, range, language, t),
        ...series.map(({ key }) => `${t(`adminDashboard.trend.${key}`)}: ${formatCount(period[key], language)}`),
    ].join(', ')

    const handleKeyDown = (event: KeyboardEvent<SVGRectElement>, index: number) => {
        if (event.key === 'Escape') {
            setActive(null)
            return
        }

        const target = {
            ArrowLeft: index - 1,
            ArrowRight: index + 1,
            Home: 0,
            End: periods.length - 1,
        }[event.key]

        if (target === undefined) {
            return
        }

        event.preventDefault()
        const point = event.currentTarget.parentElement?.children[target]
        if (point instanceof SVGElement) {
            point.focus()
        }
    }

    return (
        <div ref={ref} className="relative">
            <svg role="group" aria-label={title} width="100%" height={HEIGHT} onPointerLeave={() => setActive(null)}>
                <g aria-hidden="true" className="text-xs">
                    {ticks.map((tick, index) => (
                        <g key={tick}>
                            <line
                                x1={left}
                                x2={left + plotWidth}
                                y1={y(tick)}
                                y2={y(tick)}
                                className={tick === 0 ? 'stroke-slate-300' : 'stroke-slate-100'}
                            />
                            <text
                                x={left - 8}
                                y={y(tick)}
                                textAnchor="end"
                                dominantBaseline="central"
                                className="fill-slate-600 tabular-nums"
                            >
                                {tickLabels[index]}
                            </text>
                        </g>
                    ))}

                    {/* Counted from the end, so the current period always has its label. */}
                    {periods.map((period, index) => (periods.length - 1 - index) % labelEvery === 0 && (
                        <text
                            key={period.periodStart}
                            x={x(index)}
                            y={HEIGHT - 8}
                            textAnchor="middle"
                            className="fill-slate-600"
                        >
                            {formatPeriodTick(period.periodStart, range, language)}
                        </text>
                    ))}

                    {active !== null && (
                        <line
                            x1={x(active)}
                            x2={x(active)}
                            y1={MARGIN.top}
                            y2={MARGIN.top + plotHeight}
                            className="stroke-slate-400"
                        />
                    )}

                    {series.map(({ key, dash }) => (
                        <g key={key}>
                            <polyline
                                data-testid={`line-${key}`}
                                points={periods.map((period, index) => `${x(index)},${y(period[key])}`).join(' ')}
                                fill="none"
                                stroke={trendColors[key]}
                                strokeWidth={2}
                                strokeLinejoin="round"
                                strokeDasharray={dash}
                            />
                            {periods.map((period, index) => (showMarkers || index === active) && (
                                <Marker key={period.periodStart} series={key} x={x(index)} y={y(period[key])} />
                            ))}
                        </g>
                    ))}
                </g>

                <g>
                    {periods.map((period, index) => (
                        <rect
                            key={period.periodStart}
                            role="img"
                            aria-label={pointLabel(period)}
                            tabIndex={index === tabStop ? 0 : -1}
                            x={x(index) - step / 2}
                            y={MARGIN.top}
                            width={step}
                            height={plotHeight}
                            fill="transparent"
                            className="outline-none focus-visible:stroke-indigo-600 focus-visible:stroke-2"
                            onPointerEnter={() => setActive(index)}
                            onFocus={() => {
                                setActive(index)
                                setTabStop(index)
                            }}
                            onBlur={() => setActive(null)}
                            onKeyDown={event => handleKeyDown(event, index)}
                        />
                    ))}
                </g>
            </svg>

            {activePeriod && active !== null && (
                // Beside the point, towards the middle, so it never covers the values it describes. The focused
                // point reads out the same text.
                <div
                    data-testid="trend-tooltip"
                    aria-hidden="true"
                    className="pointer-events-none absolute top-0 z-10 w-max rounded-lg border border-slate-200 bg-white px-3 py-2 text-xs shadow-lg"
                    style={x(active) < width / 2
                        ? { left: x(active) + TOOLTIP_GAP }
                        : { right: width - x(active) + TOOLTIP_GAP }}
                >
                    <p className="mb-1 text-slate-600">
                        {formatPeriodLabel(activePeriod.periodStart, range, language, t)}
                    </p>
                    {series.map(({ key, dash }) => (
                        <p key={key} className="flex items-center gap-2 text-slate-600">
                            <LineKey series={key} dash={dash} />
                            <span className="font-semibold text-slate-900">{formatCount(activePeriod[key], language)}</span>
                            {t(`adminDashboard.trend.${key}`)}
                        </p>
                    ))}
                </div>
            )}
        </div>
    )
}
