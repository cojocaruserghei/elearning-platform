import { useState } from 'react'
import { useTranslation } from 'react-i18next'

import type { Course } from '../types'

import { ChangeTeacherDialog } from './ChangeTeacherDialog'
import { InactiveTeacherBadge } from './InactiveTeacherBadge'
import { TeacherChangeHistory } from './TeacherChangeHistory'

interface CourseTeacherSectionProps {
    course: Course
    isAdmin: boolean
}

/**
 * The course's teacher on the Details tab (027 FR-001). Admins also get the inactive label, "Change teacher" on
 * courses that aren't Archived (FR-002, US1 #6) and the change history (FR-015).
 */
export function CourseTeacherSection({ course, isAdmin }: CourseTeacherSectionProps) {
    const { t } = useTranslation()
    const [changing, setChanging] = useState(false)
    const canChange = isAdmin && course.status !== 'Archived'

    return (
        <section aria-labelledby="course-teacher-heading" className="space-y-3 rounded-lg border border-slate-200 p-4">
            <div className="flex flex-wrap items-center justify-between gap-3">
                <div>
                    <h3 id="course-teacher-heading" className="text-sm font-medium text-slate-500">
                        {t('courses.teacher.label')}
                    </h3>
                    <p className="flex items-center gap-2 text-base font-medium text-slate-900">
                        {course.teacherDisplayName || t('courses.unknownTeacher')}
                        {isAdmin && course.teacherIsActive === false && <InactiveTeacherBadge />}
                    </p>
                </div>

                {canChange && (
                    <button
                        type="button"
                        onClick={() => setChanging(true)}
                        className="rounded-lg border border-slate-300 px-3 py-1.5 text-sm font-medium text-slate-700 hover:bg-slate-50"
                    >
                        {t('courses.teacher.change')}
                    </button>
                )}
            </div>

            {isAdmin && <TeacherChangeHistory courseId={course.id} />}

            {canChange && (
                <ChangeTeacherDialog open={changing} course={course} onClose={() => setChanging(false)} />
            )}
        </section>
    )
}
