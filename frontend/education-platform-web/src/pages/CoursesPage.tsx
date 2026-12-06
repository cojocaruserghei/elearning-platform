import { useTranslation } from 'react-i18next'
import { Link, useSearchParams } from 'react-router-dom'
import { Plus } from 'lucide-react'
import { PageContainer } from '../components/ui/PageContainer'
import { PageHeader } from '../components/ui/PageHeader'
import { CourseCard } from '../features/courses/components/CourseCard'
import { CourseFilters } from '../features/courses/components/CourseFilters'
import {
    EMPTY_COURSE_FILTERS,
    hasCourseFilters,
    readCourseFilters,
    toCourseListParams,
    writeCourseFilters,
    type CourseFilters as CourseFilterValues,
} from '../features/courses/course-filters'
import { useCourses } from '../features/courses/hooks/use-courses'
import { useCourseViewer } from '../features/courses/hooks/use-course-viewer'

const PAGE_SIZE = 10

export function CoursesPage() {
    const { t } = useTranslation()
    const [searchParams, setSearchParams] = useSearchParams()
    const { viewer } = useCourseViewer()
    // 007 US1 scenario 1: Students don't see "New course".
    const canCreate = Boolean(viewer && (viewer.isAdmin || viewer.isTeacher))
    // 016 US1: only Admins get the filters; the page number lives in the address for everyone.
    const isAdmin = Boolean(viewer?.isAdmin)
    const { filters: addressFilters, page: pageNumber } = readCourseFilters(searchParams)
    const filters = isAdmin ? addressFilters : EMPTY_COURSE_FILTERS
    const filtered = hasCourseFilters(filters)

    const { data, isLoading, isError, refetch } = useCourses({
        pageNumber,
        pageSize: PAGE_SIZE,
        ...toCourseListParams(filters),
    })

    const totalPages = data?.totalPages ?? 0

    const setPage = (page: number) => {
        setSearchParams(writeCourseFilters(filters, page))
    }

    // Changing a filter starts again at page 1 (contracts/admin-ui.md).
    const changeFilters = (next: CourseFilterValues) => {
        setSearchParams(writeCourseFilters(next), { replace: next.search !== filters.search })
    }

    const goToPreviousPage = () => {
        setPage(Math.max(1, pageNumber - 1))
    }

    const goToNextPage = () => {
        setPage(Math.min(totalPages, pageNumber + 1))
    }

    return (
        <PageContainer>
            <PageHeader
                title={t('courses.title')}
                description={t('courses.description')}
                actions={canCreate && (
                    <Link
                        to="/courses/new"
                        className="inline-flex items-center gap-2 rounded-lg bg-blue-600 px-4 py-2 text-sm font-medium text-white hover:bg-blue-700"
                    >
                        <Plus aria-hidden="true" className="size-4" />
                        {t('courses.create.button')}
                    </Link>
                )}
            />

            {isAdmin && (
                <div className="mb-5">
                    <CourseFilters filters={filters} onChange={changeFilters} />
                </div>
            )}

            {isLoading && (
                <div className="rounded-xl border border-slate-200 bg-white p-8 text-center">
                    <p className="text-sm text-slate-500" role="status">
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
                        {t('common.unexpectedError')}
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

                    {data.items.length === 0 && filtered && (
                        <div className="rounded-xl border border-slate-200 bg-white p-8 text-center">
                            <p className="text-slate-500">
                                {t('courses.noMatches')}
                            </p>

                            <button
                                type="button"
                                onClick={() => changeFilters(EMPTY_COURSE_FILTERS)}
                                className="mt-4 rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
                            >
                                {t('courses.clearFilters')}
                            </button>
                        </div>
                    )}

                    {data.items.length === 0 && !filtered && (
                        <div className="rounded-xl border border-slate-200 bg-white p-8 text-center">
                            <p className="text-slate-500">
                                {t('courses.noCourses')}
                            </p>
                        </div>
                    )}

                    {data.items.length > 0 && (
                        <>
                            <div className="grid gap-5 sm:grid-cols-2 xl:grid-cols-3">
                                {data.items.map(course => (
                                    <CourseCard key={course.id} course={course} viewer={viewer} />
                                ))}
                            </div>

                            {totalPages > 1 && (
                                <div className="flex items-center justify-between border-t border-slate-200 pt-5">
                                    <p className="text-sm text-slate-500">
                                        {t('courses.pagination', {
                                            currentPage: data.pageNumber,
                                            totalPages: data.totalPages,
                                        })}
                                    </p>

                                    <div className="flex items-center gap-2">
                                        <button
                                            type="button"
                                            onClick={goToPreviousPage}
                                            disabled={pageNumber <= 1 || isLoading}
                                            className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50"
                                        >
                                            {t('common.previous')}
                                        </button>

                                        <button
                                            type="button"
                                            onClick={goToNextPage}
                                            disabled={pageNumber >= totalPages || isLoading}
                                            className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50"
                                        >
                                            {t('common.next')}
                                        </button>
                                    </div>
                                </div>
                            )}
                        </>
                    )}
                </div>
            )}
        </PageContainer>
    )
}
