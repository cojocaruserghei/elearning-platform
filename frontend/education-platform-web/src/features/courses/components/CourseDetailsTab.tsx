import { useTranslation } from 'react-i18next'

import { MarkdownContent } from '../../../components/ui/MarkdownContent'
import { useToast } from '../../../components/ui/Toast'
import { getProblemMessageKey } from '../../../lib/problem-messages'
import { CoverEditor } from '../../course-covers/components/CoverEditor'
import { toCourseRequest } from '../course-validation'
import { useUpdateCourse } from '../hooks/use-course-mutations'
import type { Course } from '../types'

import { CourseForm } from './CourseForm'
import { CourseTeacherSection } from './CourseTeacherSection'

interface CourseDetailsTabProps {
    course: Course
    canEdit: boolean
    /** 027: Admins see the teacher's status and history and may change the teacher. */
    isAdmin: boolean
    onDirtyChange: (dirty: boolean) => void
}

/** Edits the title and description; read-only when the course is Archived (007 US2). */
export function CourseDetailsTab({ course, canEdit, isAdmin, onDirtyChange }: CourseDetailsTabProps) {
    const { t } = useTranslation()
    const { showToast } = useToast()
    const updateCourse = useUpdateCourse(course.id)

    // 019 FR-002, research R8: this tab shows only to the owner and Admins, who may change the cover in
    // every status, Archived included. The create form has no cover (FR-014).
    const coverEditor = <CoverEditor course={course} />
    const teacherSection = <CourseTeacherSection course={course} isAdmin={isAdmin} />

    if (!canEdit) {
        return (
            <div className="space-y-4">
                {coverEditor}
                {teacherSection}
                <p className="rounded-lg bg-slate-50 px-4 py-3 text-sm text-slate-600">
                    {t('courses.manage.readOnly')}
                </p>
                <h3 className="text-lg font-semibold text-slate-900">{course.title}</h3>
                {course.description
                    ? <MarkdownContent>{course.description}</MarkdownContent>
                    : <p className="text-sm text-slate-500">{t('courses.noDescription')}</p>}
            </div>
        )
    }

    return (
        <div className="space-y-6">
            {coverEditor}
            {teacherSection}
            <CourseForm
                // A new key after each save starts the form from the saved values.
                key={course.updatedAt}
                initialTitle={course.title}
                initialDescription={course.description ?? ''}
                submitLabel={t('common.save')}
                pending={updateCourse.isPending}
                serverError={updateCourse.isError ? t(getProblemMessageKey('updateCourse', updateCourse.error)) : null}
                onDirtyChange={onDirtyChange}
                onSubmit={values => updateCourse.mutate(toCourseRequest(values), {
                    onSuccess: () => {
                        showToast(t('courses.manage.saved'))
                        onDirtyChange(false)
                    },
                })}
            />
        </div>
    )
}
