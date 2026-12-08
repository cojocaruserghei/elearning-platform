import { ArrowLeft, BadgeCheck, CalendarDays, FileText, PlayCircle } from 'lucide-react'
import type { LucideIcon } from 'lucide-react'
import { Fragment } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'

import { StatusBadge } from '../../../../components/ui/StatusBadge'
import type { CourseCounts } from '../../enrolled-course'
import type { Course } from '../../types'

interface CountItem {
    key: string
    icon: LucideIcon
    count: number | null
}

/** The back link, the Enrolled badge, the title with its status, and the counts (021 FR-004). */
export function EnrolledCourseHeader({ course, counts }: { course: Course; counts: CourseCounts }) {
    const { t } = useTranslation()

    const items: CountItem[] = [
        { key: 'sessions', icon: CalendarDays, count: counts.sessions },
        { key: 'materials', icon: FileText, count: counts.materials },
        { key: 'recordings', icon: PlayCircle, count: counts.readyRecordings },
    ]
    const shown = items.filter(item => item.count !== null)

    return (
        <div className="space-y-3">
            <div className="flex items-center justify-between gap-4">
                <Link to="/courses" className="inline-flex items-center gap-1.5 text-sm text-slate-500 hover:text-slate-700">
                    <ArrowLeft aria-hidden="true" className="size-4" />
                    {t('courses.backToCourses')}
                </Link>
                <span className="inline-flex shrink-0 items-center gap-1 rounded-full bg-blue-50 px-2.5 py-0.5 text-xs font-medium text-blue-800 ring-1 ring-blue-200 ring-inset">
                    <BadgeCheck aria-hidden="true" className="size-3.5" />
                    {t('courses.enrolled.badge')}
                </span>
            </div>

            <div className="flex flex-wrap items-center gap-3">
                <h2 className="text-2xl font-semibold tracking-tight break-words text-slate-900 sm:text-3xl">{course.title}</h2>
                <StatusBadge status={course.status} />
            </div>

            {shown.length > 0 && (
                <p className="flex flex-wrap items-center gap-x-3 gap-y-1 text-sm text-slate-500" data-testid="course-counts">
                    {shown.map((item, index) => (
                        <Fragment key={item.key}>
                            {index > 0 && <span aria-hidden="true">·</span>}
                            <span className="inline-flex items-center gap-1.5 tabular-nums">
                                <item.icon aria-hidden="true" className="size-4" />
                                {t(`courses.enrolled.counts.${item.key}`, { count: item.count ?? 0 })}
                            </span>
                        </Fragment>
                    ))}
                </p>
            )}
        </div>
    )
}
