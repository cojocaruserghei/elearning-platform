import { useTranslation } from 'react-i18next'

import { barColor } from '../chart-colors'
import { formatCount } from '../format'
import { useElementWidth } from '../hooks/use-element-width'
import type { CourseSizeGroup } from '../types'
import { ChartWithTable } from './ChartWithTable'

const ROW_HEIGHT = 44
const BAR_HEIGHT = 22
const LABEL_WIDTH = 64
const VALUE_WIDTH = 56
const CORNER = 4

/** A bar with a straight start and a rounded end. */
function barPath(x: number, y: number, width: number, height: number): string {
    const corner = Math.min(CORNER, width)

    return `M${x},${y}h${width - corner}a${corner},${corner} 0 0 1 ${corner},${corner}` +
        `v${height - 2 * corner}a${corner},${corner} 0 0 1 ${-corner},${corner}h${corner - width}z`
}

/** "0", "1–10", "11–50" or "51+", from the bounds the API sends. */
function groupLabel({ minStudents, maxStudents }: CourseSizeGroup): string {
    if (maxStudents === null) {
        return `${minStudents}+`
    }

    return minStudents === maxStudents ? String(minStudents) : `${minStudents}–${maxStudents}`
}

/** Published and Archived courses by number of enrolled students (028 FR-007). */
export function CourseSizeChart({ groups }: { groups: CourseSizeGroup[] }) {
    const { t, i18n } = useTranslation()
    const { ref, width } = useElementWidth(480)
    const language = i18n.language

    const title = t('adminDashboard.courseSizes.title')
    const largest = Math.max(1, ...groups.map(group => group.courseCount))
    const plotWidth = Math.max(0, width - LABEL_WIDTH - VALUE_WIDTH)
    const bars = groups.map(group => ({
        key: group.key,
        label: groupLabel(group),
        value: formatCount(group.courseCount, language),
        length: group.courseCount / largest * plotWidth,
    }))

    return (
        <ChartWithTable
            title={title}
            columns={[t('adminDashboard.columns.students'), t('adminDashboard.columns.courses')]}
            rows={bars.map(bar => [bar.label, bar.value])}
        >
            <div ref={ref}>
                <div className="mb-1 flex justify-between text-xs text-slate-600">
                    <span>{t('adminDashboard.columns.students')}</span>
                    <span>{t('adminDashboard.columns.courses')}</span>
                </div>
                <svg
                    role="img"
                    aria-label={`${title}. ${bars.map(bar => t('adminDashboard.courseSizes.bar', bar)).join('; ')}`}
                    width="100%"
                    height={groups.length * ROW_HEIGHT}
                >
                    <line
                        x1={LABEL_WIDTH}
                        x2={LABEL_WIDTH}
                        y1={0}
                        y2={groups.length * ROW_HEIGHT}
                        className="stroke-slate-300"
                    />
                    {bars.map((bar, index) => {
                        const middle = (index + 0.5) * ROW_HEIGHT

                        return (
                            <g key={bar.key}>
                                <text x={0} y={middle} dominantBaseline="central" className="fill-slate-700 text-sm">
                                    {bar.label}
                                </text>
                                {bar.length > 0 && (
                                    <path
                                        data-testid={`bar-${bar.key}`}
                                        d={barPath(LABEL_WIDTH, middle - BAR_HEIGHT / 2, Math.max(2, bar.length), BAR_HEIGHT)}
                                        fill={barColor}
                                    />
                                )}
                                <text
                                    x={LABEL_WIDTH + bar.length + 8}
                                    y={middle}
                                    dominantBaseline="central"
                                    className="fill-slate-900 text-sm font-semibold"
                                >
                                    {bar.value}
                                </text>
                            </g>
                        )
                    })}
                </svg>
            </div>
        </ChartWithTable>
    )
}
