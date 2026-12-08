import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'

import { MarkdownContent } from '../../../components/ui/MarkdownContent'
import { StatusBadge } from '../../../components/ui/StatusBadge'
import { formatSessionTime, formatTimeOfDay } from '../../../lib/date-time'
import { CourseCover } from '../../course-covers/components/CourseCover'
import { useCourseSessions } from '../../course-sessions/hooks/use-course-sessions'
import { useMyCourseEnrollment } from '../../enrollments/hooks/use-my-course-enrollment'
import type { Course } from '../types'
import { EnrolledCourseView } from './enrolled/EnrolledCourseView'

/**
 * What everyone who isn't the owner or an Admin sees. A Student with an Active enrollment gets the 021
 * workspace (`EnrolledCourseView`); everyone else keeps the 007 view: the banner, the description and the
 * sessions, with no actions (021 research R1, R6). The page waits for the enrollment so it never flashes
 * the wrong layout; when the enrollment can't be read, the 007 view is shown.
 */
export function CourseStudentView({ course }: { course: Course }) {
    const { t } = useTranslation()
    const { data: enrollment, isLoading } = useMyCourseEnrollment(course.id, true)

    if (isLoading) {
        return (
            <div className="space-y-4" aria-busy="true" aria-label={t('common.loading')} data-testid="course-skeleton">
                <div className="h-8 w-1/2 animate-pulse rounded bg-slate-100" />
                <div className="h-48 animate-pulse rounded-xl bg-slate-100" />
            </div>
        )
    }

    if (enrollment?.status === 'Active') {
        return <EnrolledCourseView course={course} />
    }

    return <PublicCourseView course={course} />
}

/** The 007 view for viewers without an Active enrollment: the banner, the description and the sessions. */
function PublicCourseView({ course }: { course: Course }) {
    const { t, i18n } = useTranslation()
    const { data: sessions, isLoading, isError } = useCourseSessions(course.id)
    return (
        <div>
            {/* 019 FR-009: the banner above the header. */}
            <CourseCover url={course.coverBannerUrl} title={course.title} size="banner" className="mb-6 max-h-72 rounded-xl" />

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
                                    <StatusBadge status={session.status} />
                                </li>
                            ))}
                        </ul>
                    )}
                </section>
            </div>
        </div>
    )
}
