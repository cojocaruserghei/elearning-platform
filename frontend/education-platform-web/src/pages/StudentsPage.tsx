import { useCallback, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'

import { PageContainer } from '../components/ui/PageContainer'
import { PageHeader } from '../components/ui/PageHeader'
import { StudentRow } from '../features/students/components/StudentRow'
import { StudentsFilters } from '../features/students/components/StudentsFilters'
import { EMPTY_STUDENT_FILTERS, hasStudentFilters, type StudentsFilterValues } from '../features/students/filters'
import { useMyStudents } from '../features/students/hooks/use-my-students'

const PAGE_SIZE = 20

/** `/students` (018 US4): everyone who is or was enrolled in the teacher's courses. View only. */
export function StudentsPage() {
    const { t } = useTranslation()
    const [filters, setFilters] = useState<StudentsFilterValues>(EMPTY_STUDENT_FILTERS)
    const [page, setPage] = useState(1)

    const changeFilters = useCallback((next: StudentsFilterValues) => {
        setFilters(next)
        setPage(1)
    }, [])

    const { data, isPending, isError, isFetching, refetch } = useMyStudents({
        search: filters.search,
        courseId: filters.courseId || undefined,
        status: filters.status,
        page,
        pageSize: PAGE_SIZE,
    })

    const students = data?.items ?? []
    const filtered = hasStudentFilters(filters)

    return (
        <PageContainer>
            <PageHeader title={t('students.title')} description={t('students.subtitle')} />

            <StudentsFilters value={filters} courses={data?.courses ?? []} onChange={changeFilters} />

            <div className="mt-4">
                {isError && (
                    <div role="alert" className="mb-4 rounded-lg border border-red-200 bg-red-50 p-4 text-sm text-red-700">
                        {t('students.loadError')}
                        <button
                            type="button"
                            onClick={() => void refetch()}
                            disabled={isFetching}
                            className="ml-3 font-medium underline disabled:opacity-50"
                        >
                            {t('common.retry')}
                        </button>
                    </div>
                )}

                {isPending && !isError && (
                    <div className="space-y-2" aria-busy="true" aria-label={t('common.loading')} data-testid="students-skeleton">
                        {[0, 1, 2, 3].map(index => <div key={index} className="h-16 animate-pulse rounded-lg bg-slate-100" />)}
                    </div>
                )}

                {data && students.length === 0 && (
                    <div className="rounded-lg border border-dashed border-slate-300 p-6 text-center text-sm text-slate-500">
                        {filtered ? (
                            <>
                                <p>{t('students.noMatch')}</p>
                                <button
                                    type="button"
                                    onClick={() => changeFilters(EMPTY_STUDENT_FILTERS)}
                                    className="mt-2 font-medium text-sky-700 hover:underline"
                                >
                                    {t('students.clearFilters')}
                                </button>
                            </>
                        ) : (
                            <>
                                <p className="font-medium text-slate-700">{t('students.empty')}</p>
                                <p className="mt-1">{t('students.emptyHint')}</p>
                                <Link to="/courses" className="mt-2 inline-block font-medium text-sky-700 hover:underline">
                                    {t('students.openCourses')}
                                </Link>
                            </>
                        )}
                    </div>
                )}

                {students.length > 0 && (
                    <ul className="divide-y divide-slate-100 rounded-xl border border-slate-200 bg-white">
                        {students.map(student => <StudentRow key={student.studentId} student={student} />)}
                    </ul>
                )}

                {(data?.totalPages ?? 0) > 1 && (
                    <div className="mt-4 flex items-center justify-between">
                        <p className="text-sm text-slate-500">
                            {t('courses.pagination', { currentPage: data!.page, totalPages: data!.totalPages })}
                        </p>
                        <div className="flex gap-2">
                            <button
                                type="button"
                                disabled={page <= 1}
                                onClick={() => setPage(current => current - 1)}
                                className="rounded-lg border border-slate-300 px-3 py-1.5 text-sm text-slate-700 disabled:opacity-50"
                            >
                                {t('common.previous')}
                            </button>
                            <button
                                type="button"
                                disabled={page >= (data?.totalPages ?? 1)}
                                onClick={() => setPage(current => current + 1)}
                                className="rounded-lg border border-slate-300 px-3 py-1.5 text-sm text-slate-700 disabled:opacity-50"
                            >
                                {t('common.next')}
                            </button>
                        </div>
                    </div>
                )}
            </div>
        </PageContainer>
    )
}
