import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'

import { Avatar } from '../../../components/ui/Avatar'
import { formatDate } from '../../../lib/date-time'
import type { TeacherStudent, TeacherStudentCourse } from '../types'

function CourseChip({ course }: { course: TeacherStudentCourse }) {
    const { t } = useTranslation()
    const enrolled = course.enrollmentStatus === 'Active'

    return (
        <li
            className={`inline-flex flex-wrap items-center gap-1.5 rounded-full border px-2.5 py-1 text-xs ${
                enrolled ? 'border-emerald-200 bg-emerald-50 text-emerald-800' : 'border-slate-200 bg-slate-50 text-slate-600'
            }`}
        >
            <span className="font-medium">{course.courseTitle}</span>
            <span aria-hidden="true">·</span>
            <span>{enrolled ? t('students.statuses.enrolled') : t('students.statuses.left')}</span>
            {!enrolled && course.wasRemoved && (
                <span className="text-slate-500">({t('students.removedByYou')})</span>
            )}
            {course.courseStatus === 'Archived' && (
                <span className="rounded bg-slate-200 px-1.5 text-[11px] text-slate-700">{t('students.archived')}</span>
            )}
        </li>
    )
}

/** One student (018 FR-013). View only: no actions (FR-021). */
export function StudentRow({ student }: { student: TeacherStudent }) {
    const { t, i18n } = useTranslation()

    return (
        <li className="flex flex-col gap-3 p-4 sm:flex-row sm:items-start">
            <Avatar name={student.displayName} avatarUrl={student.avatarUrl} size="md" decorative />
            <div className="min-w-0 flex-1">
                <div className="flex flex-wrap items-center gap-2">
                    <Link to={`/users/${student.studentId}`} className="font-medium text-slate-900 hover:underline">
                        {student.displayName}
                    </Link>
                    {!student.isActive && (
                        <span className="rounded-full bg-slate-200 px-2 py-0.5 text-xs font-medium text-slate-700">
                            {t('students.inactive')}
                        </span>
                    )}
                </div>
                {student.email && <p className="truncate text-sm text-slate-600">{student.email}</p>}
                <p className="text-xs text-slate-500">
                    {t('students.since', { date: formatDate(student.firstEnrolledAt, i18n.language) })}
                </p>
                <ul className="mt-2 flex flex-wrap gap-2" aria-label={t('students.coursesLabel')}>
                    {student.courses.map(course => <CourseChip key={course.courseId} course={course} />)}
                </ul>
            </div>
        </li>
    )
}
