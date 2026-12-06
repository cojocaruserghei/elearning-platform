import { useEffect } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useSearchParams } from 'react-router-dom'

import { MarkdownContent } from '../../../components/ui/MarkdownContent'
import { StatusBadge } from '../../../components/ui/StatusBadge'
import { formatSessionTime, formatTimeOfDay } from '../../../lib/date-time'
import { SessionClassroomLink } from '../../course-sessions/components/SessionClassroomLink'
import { useCourseSessions } from '../../course-sessions/hooks/use-course-sessions'
import { useMyCourseEnrollment } from '../../enrollments/hooks/use-my-course-enrollment'
import { FaqSection } from '../../faq/components/FaqSection'
import { MaterialsSection } from '../../materials/components/MaterialsSection'
import { RecordingsSection } from '../../recordings/components/RecordingsSection'
import type { Course } from '../types'

/**
 * What everyone who isn't the owner or an Admin sees: the description and the sessions, no actions
 * (007 US2). Students with an Active enrollment also see the course content (012 US2, US4) and its
 * recordings (013 US2); `?tab=materials`, `?tab=faq` and `?tab=recordings` scroll to them.
 */
export function CourseStudentView({ course }: { course: Course }) {
    const { t, i18n } = useTranslation()
    const { data: sessions, isLoading, isError } = useCourseSessions(course.id)
    const { data: enrollment } = useMyCourseEnrollment(course.id, true)
    const [searchParams] = useSearchParams()
    const section = searchParams.get('tab')
    const enrolled = enrollment?.status === 'Active'

    useEffect(() => {
        if (enrolled && section) {
            document.getElementById(section)?.scrollIntoView({ block: 'start' })
        }
    }, [enrolled, section])

    return (
        <div className="space-y-6">
            <div className="space-y-2">
                <Link to="/courses" className="text-sm text-slate-500 hover:text-slate-700">
                    ← {t('courses.backToCourses')}
                </Link>
                <div className="flex flex-wrap items-center gap-3">
                    <h2 className="text-2xl font-semibold tracking-tight break-words text-slate-900">{course.title}</h2>
                    <StatusBadge status={course.status} />
                </div>
            </div>

            <section className="rounded-xl border border-slate-200 bg-white p-6 shadow-sm">
                {course.description
                    ? <MarkdownContent>{course.description}</MarkdownContent>
                    : <p className="text-sm text-slate-500">{t('courses.noDescription')}</p>}
            </section>

            <section className="space-y-3">
                <h3 className="text-lg font-semibold text-slate-900">{t('sessions.heading')}</h3>
                {isLoading && <div className="h-16 animate-pulse rounded-lg bg-slate-100" aria-busy="true" />}
                {isError && <p className="text-sm text-slate-500">{t('sessions.loadError')}</p>}
                {sessions && sessions.length === 0 && <p className="text-sm text-slate-500">{t('sessions.empty')}</p>}
                {sessions && sessions.length > 0 && (
                    <ul className="divide-y divide-slate-100 rounded-xl border border-slate-200 bg-white">
                        {sessions.map(session => (
                            <li key={session.id} className="flex flex-wrap items-center justify-between gap-3 px-4 py-3">
                                <div className="min-w-0">
                                    <p className="font-medium break-words text-slate-900">{session.title}</p>
                                    <p className="text-sm text-slate-500">
                                        {formatSessionTime(session.startsAt, i18n.language)} – {formatTimeOfDay(session.endsAt, i18n.language)}
                                    </p>
                                </div>
                                <div className="flex items-center gap-2">
                                    {/* 017 FR-016: Active students only. */}
                                    {enrolled && <SessionClassroomLink session={session} />}
                                    <StatusBadge status={session.status} />
                                </div>
                            </li>
                        ))}
                    </ul>
                )}
            </section>

            {enrolled && <MaterialsSection courseId={course.id} />}
            {enrolled && <FaqSection courseId={course.id} />}
            {enrolled && <RecordingsSection courseId={course.id} />}
        </div>
    )
}
