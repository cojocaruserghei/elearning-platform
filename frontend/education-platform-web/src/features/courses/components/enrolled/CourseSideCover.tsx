import { useTranslation } from 'react-i18next'

import { CourseCover } from '../../../course-covers/components/CourseCover'
import type { Course } from '../../types'

/** The card-size cover in the side column, with the Student's enrollment status (021 FR-011, research R6). */
export function CourseSideCover({ course }: { course: Course }) {
    const { t } = useTranslation()

    return (
        <div className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm">
            <CourseCover url={course.coverUrl} title={course.title} size="card" />
            <div className="flex items-center justify-between gap-3 border-t border-slate-200 px-4 py-3">
                <span className="text-xs text-slate-500">{t('courses.enrolled.courseStatus')}</span>
                <span className="rounded-full bg-emerald-50 px-2.5 py-0.5 text-xs font-medium text-emerald-800 ring-1 ring-emerald-200 ring-inset">
                    {t('courses.enrolled.activeEnrollment')}
                </span>
            </div>
        </div>
    )
}
