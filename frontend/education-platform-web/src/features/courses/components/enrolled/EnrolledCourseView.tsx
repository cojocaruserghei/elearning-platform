import { useTranslation } from 'react-i18next'

import { MarkdownContent } from '../../../../components/ui/MarkdownContent'
import { useCourseSessions } from '../../../course-sessions/hooks/use-course-sessions'
import { useFaq } from '../../../faq/hooks/use-faq'
import { useMaterials } from '../../../materials/hooks/use-materials'
import { useQuestions } from '../../../questions/hooks/use-questions'
import { useCourseRecordings } from '../../../recordings/hooks/use-recordings'
import { courseCounts } from '../../enrolled-course'
import type { Course } from '../../types'
import { CourseSideCover } from './CourseSideCover'
import { EnrolledCourseHeader } from './EnrolledCourseHeader'
import { EnrolledCourseTabs } from './EnrolledCourseTabs'
import { QuickAccessCard } from './QuickAccessCard'
import { UpNextCard } from './UpNextCard'

/**
 * What a Student with an Active enrollment sees (021, specs/design/student_enrolledcourse_view.html): the
 * header, a main column and a side column that stays in view on wide screens. Below `lg` the columns stack,
 * main column first. The queries are the ones the sections use, so nothing is fetched twice (research R7).
 */
export function EnrolledCourseView({ course }: { course: Course }) {
    const { t } = useTranslation()
    const sessions = useCourseSessions(course.id)
    const materials = useMaterials(course.id)
    const recordings = useCourseRecordings(course.id)
    const faq = useFaq(course.id)
    const questions = useQuestions(course.id)

    const counts = courseCounts({
        sessions: sessions.isError ? undefined : sessions.data,
        materials: materials.isError ? undefined : materials.data?.materials,
        recordings: recordings.isError ? undefined : recordings.data?.recordings,
        faq: faq.isError ? undefined : faq.data?.items,
        questions: questions.isError ? undefined : questions.data?.totalCount,
    })

    return (
        <div className="space-y-6">
            <EnrolledCourseHeader course={course} counts={counts} />

            <div className="grid grid-cols-1 items-start gap-6 lg:grid-cols-12">
                <div className="min-w-0 space-y-6 lg:col-span-8">
                    <section aria-labelledby="about-heading" className="rounded-xl border border-slate-200 bg-white p-6 shadow-sm">
                        <h3 id="about-heading" className="mb-3 text-base font-semibold text-slate-900">{t('courses.enrolled.about')}</h3>
                        {course.description
                            ? <MarkdownContent>{course.description}</MarkdownContent>
                            : <p className="text-sm text-slate-500">{t('courses.noDescription')}</p>}
                    </section>

                    <EnrolledCourseTabs course={course} counts={counts} />
                </div>

                <aside className="space-y-6 lg:sticky lg:top-6 lg:col-span-4">
                    <CourseSideCover course={course} />
                    <UpNextCard courseId={course.id} />
                    <QuickAccessCard courseId={course.id} />
                </aside>
            </div>
        </div>
    )
}
