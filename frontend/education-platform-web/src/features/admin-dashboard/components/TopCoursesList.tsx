import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'

import { StatusBadge } from '../../../components/ui/StatusBadge'
import type { TopCourse } from '../types'

/** The courses with the most enrolled students; a title opens the course (028 FR-008, FR-009). */
export function TopCoursesList({ courses }: { courses: TopCourse[] }) {
    const { t } = useTranslation()

    if (courses.length === 0) {
        return (
            <p className="rounded-lg border border-dashed border-slate-300 p-8 text-center text-sm text-slate-600">
                {t('adminDashboard.topCourses.empty')}
            </p>
        )
    }

    return (
        <ol className="divide-y divide-slate-100">
            {courses.map(course => (
                <li key={course.courseId} className="flex items-center gap-3 py-3 first:pt-0">
                    <span className="flex size-7 shrink-0 items-center justify-center rounded-full bg-slate-100 text-sm font-semibold text-slate-700">
                        {course.rank}
                    </span>
                    {/* On a phone the status and the number go under the title, so the title keeps the width. */}
                    <div className="flex min-w-0 flex-1 flex-col gap-2 sm:flex-row sm:items-center sm:gap-3">
                        <div className="min-w-0 flex-1">
                            <Link
                                to={`/courses/${course.courseId}`}
                                className="text-sm font-medium wrap-anywhere text-slate-900 hover:text-indigo-700 hover:underline"
                            >
                                {course.title}
                            </Link>
                            <p className="truncate text-xs text-slate-600">{course.teacherDisplayName}</p>
                        </div>
                        <div className="flex shrink-0 items-center gap-3">
                            <StatusBadge status={course.status} />
                            <span className="text-sm font-semibold text-slate-900">
                                {t('adminDashboard.topCourses.students', { count: course.enrolledStudents })}
                            </span>
                        </div>
                    </div>
                </li>
            ))}
        </ol>
    )
}
