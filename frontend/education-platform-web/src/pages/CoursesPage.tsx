import { useTranslation } from 'react-i18next'

import { PageContainer } from '../components/ui/PageContainer'
import { PageHeader } from '../components/ui/PageHeader'
import { useCourses } from '../features/courses/hooks/use-courses'

export function CoursesPage() {
    const { t } = useTranslation()
    const { data, isLoading, isError, error, refetch } = useCourses({
        pageNumber: 1,
        pageSize: 10,
    })

    return (
        <PageContainer>
            <PageHeader
                title={t('courses.title')}
                description={t('courses.description')}
            />

            {isLoading && (
                <div className="rounded-xl border border-slate-200 bg-white p-8 text-center">
                    <p className="text-sm text-slate-500">
                        {t('common.loading')}
                    </p>
                </div>
            )}

            {isError && (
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
            )}

            {data && (
                <div className="space-y-4">
                    <div className="flex items-center justify-between">
                        <p className="text-sm text-slate-500">
                            {t('courses.totalCourses', {
                                count: data.totalCount,
                            })}
                        </p>
                    </div>

                    {data.items.length === 0 ? (
                        <div className="rounded-xl border border-slate-200 bg-white p-8 text-center">
                            <p className="text-slate-500">
                                {t('courses.empty')}
                            </p>
                        </div>
                    ) : (
                        <div className="grid gap-5 sm:grid-cols-2 xl:grid-cols-3">
                            {data.items.map((course) => (
                                <article
                                    key={course.id}
                                    className="rounded-xl border border-slate-200 bg-white p-5 shadow-sm"
                                >
                                    <div className="flex items-start justify-between gap-3">
                                        <h3 className="font-semibold text-slate-900">
                                            {course.title}
                                        </h3>

                                        <span className="shrink-0 rounded-full bg-slate-100 px-2.5 py-1 text-xs font-medium text-slate-600">
                      {t(`courses.status.${course.status}`)}
                    </span>
                                    </div>

                                    <p className="mt-3 line-clamp-3 min-h-12 text-sm text-slate-500">
                                        {course.description || t('courses.noDescription')}
                                    </p>

                                    <div className="mt-5 border-t border-slate-100 pt-4">
                                        <p className="text-xs text-slate-400">
                                            {t('courses.updatedAt', {
                                                date: new Date(course.updatedAt).toLocaleDateString(),
                                            })}
                                        </p>
                                    </div>
                                </article>
                            ))}
                        </div>
                    )}
                </div>
            )}
        </PageContainer>
    )
}
