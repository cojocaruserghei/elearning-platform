import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router-dom'

import { PageContainer } from '../components/ui/PageContainer'
import { PageHeader } from '../components/ui/PageHeader'
import { useToast } from '../components/ui/Toast'
import { CourseForm } from '../features/courses/components/CourseForm'
import { toCourseRequest } from '../features/courses/course-validation'
import { useCourseViewer } from '../features/courses/hooks/use-course-viewer'
import { useCreateCourse } from '../features/courses/hooks/use-course-mutations'
import { getProblemMessageKey } from '../lib/problem-messages'

/** `/courses/new` (007 US1). Teachers create their own course; Admins pick the teacher. */
export function CreateCoursePage() {
    const { t } = useTranslation()
    const navigate = useNavigate()
    const { showToast } = useToast()
    const { viewer } = useCourseViewer()
    const createCourse = useCreateCourse()
    const isAdmin = viewer?.isAdmin ?? false

    return (
        <PageContainer className="max-w-3xl">
            <PageHeader title={t('courses.create.title')} description={t('courses.create.description')} />

            <div className="rounded-xl border border-slate-200 bg-white p-6 shadow-sm">
                <CourseForm
                    withTeacherPicker={isAdmin}
                    submitLabel={t('courses.create.submit')}
                    pending={createCourse.isPending}
                    serverError={createCourse.isError
                        ? t(getProblemMessageKey('createCourse', createCourse.error))
                        : null}
                    onCancel={() => navigate('/courses')}
                    onSubmit={values => {
                        createCourse.mutate(
                            {
                                ...toCourseRequest(values),
                                ...(isAdmin && values.teacherId ? { teacherId: values.teacherId } : {}),
                            },
                            {
                                // FR-002: back to the list, where the new Draft is the first card.
                                onSuccess: () => {
                                    showToast(t('courses.create.created'))
                                    navigate('/courses')
                                },
                            },
                        )
                    }}
                />
            </div>
        </PageContainer>
    )
}
