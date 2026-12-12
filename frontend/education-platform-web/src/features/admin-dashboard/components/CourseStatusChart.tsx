import { useState } from 'react'
import { useTranslation } from 'react-i18next'

import { courseStatusColors } from '../chart-colors'
import { formatCount, formatShare } from '../format'
import type { DashboardCourseStatus, DashboardSummary } from '../types'
import { ChartWithTable } from './ChartWithTable'

const SIZE = 184
const THICKNESS = 22
const RADIUS = (SIZE - THICKNESS) / 2
const CIRCUMFERENCE = 2 * Math.PI * RADIUS
const GAP = 2

const statuses: { status: DashboardCourseStatus, field: 'published' | 'draft' | 'archived' }[] = [
    { status: 'Published', field: 'published' },
    { status: 'Draft', field: 'draft' },
    { status: 'Archived', field: 'archived' },
]

/** All courses by status (028 FR-003): a ring with the total inside, and each status's count and share beside it. */
export function CourseStatusChart({ courses }: { courses: DashboardSummary['courses'] }) {
    const { t, i18n } = useTranslation()
    const [active, setActive] = useState<DashboardCourseStatus | null>(null)
    const language = i18n.language

    const items = statuses.map(({ status, field }, index) => {
        const before = statuses.slice(0, index).reduce((sum, previous) => sum + courses[previous.field], 0)

        return {
            status,
            count: courses[field],
            label: t(`status.${field}`),
            value: formatCount(courses[field], language),
            share: formatShare(courses[field], courses.total, language),
            offset: before / courses.total * CIRCUMFERENCE,
            length: courses[field] / courses.total * CIRCUMFERENCE,
        }
    })
    const segments = items.filter(item => item.count > 0)
    const gap = segments.length > 1 ? GAP : 0

    return (
        <ChartWithTable
            title={t('adminDashboard.courseStatus.title')}
            columns={[
                t('adminDashboard.columns.status'),
                t('adminDashboard.columns.courses'),
                t('adminDashboard.columns.share'),
            ]}
            rows={items.map(item => [item.label, item.value, item.share])}
        >
            <div className="flex flex-col items-center gap-6 sm:flex-row sm:justify-center sm:gap-10">
                {/* The list beside it has the same values as text. */}
                <svg width={SIZE} height={SIZE} viewBox={`0 0 ${SIZE} ${SIZE}`} aria-hidden="true" className="shrink-0">
                    <g transform={`rotate(-90 ${SIZE / 2} ${SIZE / 2})`} fill="none" strokeWidth={THICKNESS}>
                        {segments.map(segment => (
                            <circle
                                key={segment.status}
                                data-testid={`segment-${segment.status}`}
                                cx={SIZE / 2}
                                cy={SIZE / 2}
                                r={RADIUS}
                                stroke={courseStatusColors[segment.status]}
                                strokeDasharray={`${Math.max(1, segment.length - gap)} ${CIRCUMFERENCE}`}
                                strokeDashoffset={-segment.offset}
                                opacity={active === null || active === segment.status ? 1 : 0.35}
                                pointerEvents="stroke"
                                onPointerEnter={() => setActive(segment.status)}
                                onPointerLeave={() => setActive(null)}
                            />
                        ))}
                    </g>
                    <text x="50%" y="49%" textAnchor="middle" className="fill-slate-900 text-3xl font-bold">
                        {formatCount(courses.total, language)}
                    </text>
                    <text x="50%" y="61%" textAnchor="middle" className="fill-slate-600 text-xs">
                        {t('adminDashboard.courseStatus.total')}
                    </text>
                </svg>

                <div className="w-full max-w-xs">
                    <p className="sr-only">
                        {t('adminDashboard.courseStatus.totalText', { total: formatCount(courses.total, language) })}
                    </p>
                    <ul className="space-y-1">
                        {items.map(item => (
                            <li
                                key={item.status}
                                onPointerEnter={() => setActive(item.status)}
                                onPointerLeave={() => setActive(null)}
                                className={`flex items-center gap-3 rounded-lg px-3 py-2 text-sm ${active === item.status ? 'bg-slate-50' : ''}`}
                            >
                                <span
                                    aria-hidden="true"
                                    className="size-3 shrink-0 rounded-sm"
                                    style={{ backgroundColor: courseStatusColors[item.status] }}
                                />
                                <span className="flex-1 text-slate-700">{item.label}</span>
                                <span className="font-semibold text-slate-900 tabular-nums">{item.value}</span>
                                <span className="w-14 text-right text-slate-600 tabular-nums">{item.share}</span>
                            </li>
                        ))}
                    </ul>
                </div>
            </div>
        </ChartWithTable>
    )
}
