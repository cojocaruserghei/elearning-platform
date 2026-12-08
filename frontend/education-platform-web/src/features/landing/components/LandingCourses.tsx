import { useId } from 'react'
import { ArrowRight } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'

import { CatalogCourseCard } from '../../catalog/components/CatalogCourseCard'
import { useCatalogCourses } from '../../catalog/hooks/use-catalog-courses'

/** The first 6 courses of the public catalog in its default order (024 FR-003, research R2). */
const LANDING_COURSES = { page: 1, pageSize: 6 }

/** The courses section (024 contracts/ui.md section 2). */
export function LandingCourses() {
    const { t } = useTranslation()
    const headingId = useId()
    const { data, isLoading, isError, refetch } = useCatalogCourses(LANDING_COURSES)
    const courses = data?.items ?? []

    let content

    if (isLoading) {
        content = (
            <ul aria-busy="true" aria-label={t('landing.courses.loading')} className="grid gap-6 sm:grid-cols-2 lg:grid-cols-3">
                {Array.from({ length: LANDING_COURSES.pageSize }, (_, index) => (
                    <li key={index} className="h-80 animate-pulse rounded-xl border border-slate-200 bg-slate-100" />
                ))}
            </ul>
        )
    } else if (isError) {
        // The rest of the page never depends on this request (FR-011).
        content = (
            <div className="rounded-xl border border-slate-200 bg-white p-6 text-center">
                <p className="text-slate-700">{t('landing.courses.error')}</p>
                <button
                    type="button"
                    onClick={() => void refetch()}
                    className="mt-4 min-h-11 rounded-lg border border-slate-300 bg-white px-5 text-sm font-semibold text-slate-800 transition hover:bg-slate-50 focus:outline-none focus-visible:ring-2 focus-visible:ring-indigo-500 focus-visible:ring-offset-2"
                >
                    {t('landing.courses.retry')}
                </button>
            </div>
        )
    } else if (courses.length === 0) {
        content = (
            <p className="rounded-xl border border-dashed border-slate-300 bg-white p-8 text-center text-slate-600">
                {t('landing.courses.empty')}
            </p>
        )
    } else {
        content = (
            <ul aria-labelledby={headingId} className="grid gap-6 sm:grid-cols-2 lg:grid-cols-3">
                {courses.map((course) => (
                    <li key={course.id}>
                        <CatalogCourseCard course={course} />
                    </li>
                ))}
            </ul>
        )
    }

    return (
        <section className="mx-auto w-full max-w-7xl px-5 py-16 lg:px-8">
            <div className="mb-8 flex flex-wrap items-end justify-between gap-4">
                <h2 id={headingId} className="text-2xl font-bold tracking-tight text-slate-900 sm:text-3xl">
                    {t('landing.courses.title')}
                </h2>

                <Link
                    to="/catalog"
                    className="inline-flex min-h-11 items-center gap-1.5 rounded-lg px-2 text-sm font-semibold text-indigo-700 hover:text-indigo-800 focus:outline-none focus-visible:ring-2 focus-visible:ring-indigo-500"
                >
                    {t('landing.courses.browseAll')}
                    <ArrowRight size={16} aria-hidden="true" />
                </Link>
            </div>

            {content}
        </section>
    )
}
