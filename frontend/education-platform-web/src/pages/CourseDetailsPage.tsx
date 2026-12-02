
import { Link, useParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'

import { PageContainer } from '../components/ui/PageContainer'
import { PageHeader } from '../components/ui/PageHeader'
import { useCourse } from '../features/courses/hooks/use-courses'

export function CourseDetailsPage() {
    const { t } = useTranslation()
    const { id } = useParams<{ id: string }>()

    const {
        data: course,
        isLoading,
        isError,
        error,
        refetch,
    } = useCourse(id ?? '')

    if (isLoading) {
        return (
            <PageContainer>
                <p className="text-sm text-slate-500">
                    {t('common.loading')}
                </p>
            </PageContainer>
        )
    }

    if (isError || !course) {
        return (
            <PageContainer>
                <div className="rounded-xl border border-red-200 bg-red-50 p-6">
                    <p className="font-medium text-red-800">
                        {t('common.error')}
                    </p>

                    <p className="mt-1 text-sm text-red-700">
                        {error instanceof Error
                            ? error.message
                            : t('common.unexpectedError')}
                    </p>

                    <button
                        type="button"
                        onClick={() => refetch()}
                        className="mt-4 rounded-lg bg-red-700 px-4 py-2 text-sm font-medium text-white hover:bg-red-800"
                    >
                        {t('common.retry')}
                    </button>
                </div>
            </PageContainer>
        )
    }

    return (
        <PageContainer>
            <PageHeader
                title={course.title}
                description={t('courses.detailsDescription')}
                actions={
                    <Link
                        to="/courses"
                        className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
                    >
                        {t('courses.backToCourses')}
                    </Link>
                }
            />

            <div className="rounded-xl border border-slate-200 bg-white p-6 shadow-sm">
                <div className="flex flex-wrap items-center justify-between gap-3">
                    <h3 className="text-lg font-semibold text-slate-900">
                        {t('courses.courseInformation')}
                    </h3>

                    <span className="rounded-full bg-slate-100 px-3 py-1 text-xs font-medium text-slate-700">
                        {t(`courses.${course.status.toLowerCase()}`)}
                    </span>
                </div>

                <div className="mt-6 space-y-6">
                    <div>
                        <h4 className="text-sm font-medium text-slate-500">
                            {t('courses.courseTitle')}
                        </h4>
                        <p className="mt-1 text-slate-900">
                            {course.title}
                        </p>
                    </div>

                    <div>
                        <h4 className="text-sm font-medium text-slate-500">
                            {t('courses.courseDescription')}
                        </h4>
                        <p className="mt-1 whitespace-pre-wrap text-slate-700">
                            {course.description || t('courses.noDescription')}
                        </p>
                    </div>

                    <div>
                        <h4 className="text-sm font-medium text-slate-500">
                            {t('courses.createdAt')}
                        </h4>
                        <p className="mt-1 text-slate-900">
                            {new Date(course.createdAt).toLocaleString()}
                        </p>
                    </div>

                    <div>
                        <h4 className="text-sm font-medium text-slate-500">
                            {t('courses.updatedAtLabel')}
                        </h4>
                        <p className="mt-1 text-slate-900">
                            {new Date(course.updatedAt).toLocaleString()}
                        </p>
                    </div>
                </div>
            </div>
        </PageContainer>
    )
}
