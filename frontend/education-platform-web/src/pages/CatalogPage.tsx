import { useTranslation } from 'react-i18next'
import { Navigate, useSearchParams } from 'react-router-dom'

import { PageContainer } from '../components/ui/PageContainer'
import { PageHeader } from '../components/ui/PageHeader'
import {
    CATALOG_SORT_NOTE_KEYS,
    hasCatalogSearch,
    readCatalogFilters,
    writeCatalogFilters,
    type CatalogFilters as CatalogFilterValues,
} from '../features/catalog/catalog-filters'
import { CatalogCourseCard } from '../features/catalog/components/CatalogCourseCard'
import { CatalogFilters } from '../features/catalog/components/CatalogFilters'
import { CatalogRequestError } from '../features/catalog/components/CatalogRequestError'
import { useCatalogCourses } from '../features/catalog/hooks/use-catalog-courses'
import { useSignedInAdmin } from '../features/auth/hooks/use-signed-in-admin'

const PAGE_SIZE = 12

/** 006 User Story 1: the public catalog of Published courses. 020 US3: search and order it. */
export function CatalogPage() {
    const { t } = useTranslation()
    const [searchParams, setSearchParams] = useSearchParams()
    const { filters, page } = readCatalogFilters(searchParams)
    const searching = hasCatalogSearch(filters)

    const { data, isPending, isError, error, refetch, isFetching } = useCatalogCourses({
        page,
        pageSize: PAGE_SIZE,
        search: filters.search.trim() || undefined,
        sort: filters.sort === 'next' ? undefined : filters.sort,
    })

    // 016 FR-007: Admins use the one Courses list; the catalog's own filters are dropped.
    const isAdmin = useSignedInAdmin()

    if (isAdmin) {
        return <Navigate to="/courses" replace />
    }

    const goToPage = (next: number) => {
        setSearchParams(writeCatalogFilters(filters, next))
        window.scrollTo({ top: 0 })
    }

    // 020 FR-011: a new search or order starts again at page 1. Typing replaces the address entry.
    const changeFilters = (next: CatalogFilterValues) => {
        setSearchParams(writeCatalogFilters(next), { replace: next.search !== filters.search })
    }

    return (
        <PageContainer>
            <PageHeader
                title={t('catalog.title')}
                description={t('catalog.description')}
            />

            <div className="mb-5">
                <CatalogFilters filters={filters} onChange={changeFilters} />
            </div>

            {isPending && (
                <div
                    className="grid gap-5 sm:grid-cols-2 xl:grid-cols-3"
                    aria-busy="true"
                    aria-label={t('common.loading')}
                >
                    {Array.from({ length: 6 }, (_, index) => (
                        <div key={index} className="h-56 animate-pulse rounded-xl border border-slate-200 bg-white p-5">
                            <div className="h-4 w-2/3 rounded bg-slate-200" />
                            <div className="mt-3 h-3 w-1/3 rounded bg-slate-100" />
                            <div className="mt-6 h-3 w-full rounded bg-slate-100" />
                            <div className="mt-2 h-3 w-5/6 rounded bg-slate-100" />
                        </div>
                    ))}
                </div>
            )}

            {isError && <CatalogRequestError error={error} onRetry={() => void refetch()} />}

            {data && (
                <div className="space-y-6">
                    {data.items.length === 0 && searching && (
                        <div className="rounded-xl border border-slate-200 bg-white p-8 text-center">
                            <p className="font-medium text-slate-700" role="status">{t('catalog.filters.noMatchTitle')}</p>
                            <button
                                type="button"
                                onClick={() => changeFilters({ ...filters, search: '' })}
                                className="mt-4 rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
                            >
                                {t('catalog.filters.clear')}
                            </button>
                        </div>
                    )}

                    {data.items.length === 0 && !searching && (
                        <div className="rounded-xl border border-slate-200 bg-white p-8 text-center">
                            <p className="font-medium text-slate-700">{t('catalog.empty')}</p>
                            <p className="mt-1 text-sm text-slate-500">{t('catalog.emptyDescription')}</p>
                        </div>
                    )}

                    {data.items.length > 0 && (
                        <>
                            <p className="text-sm text-slate-500" role="status">
                                {t('catalog.totalCourses', { count: data.totalCount })}
                                {' · '}
                                {t(CATALOG_SORT_NOTE_KEYS[filters.sort])}
                            </p>

                            <ul className={`grid gap-5 sm:grid-cols-2 xl:grid-cols-3 ${isFetching ? 'opacity-70' : ''}`}>
                                {data.items.map(course => (
                                    <li key={course.id}>
                                        <CatalogCourseCard course={course} />
                                    </li>
                                ))}
                            </ul>
                        </>
                    )}

                    {data.totalPages > 1 && (
                        <nav
                            aria-label={t('catalog.pagination')}
                            className="flex items-center justify-between border-t border-slate-200 pt-5"
                        >
                            <button
                                type="button"
                                onClick={() => goToPage(page - 1)}
                                disabled={page <= 1}
                                className="rounded-lg border border-slate-200 bg-white px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50"
                            >
                                {t('common.previous')}
                            </button>

                            <p className="text-sm text-slate-500">
                                {t('catalog.pageOf', { page, totalPages: data.totalPages })}
                            </p>

                            <button
                                type="button"
                                onClick={() => goToPage(page + 1)}
                                disabled={page >= data.totalPages}
                                className="rounded-lg border border-slate-200 bg-white px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-50"
                            >
                                {t('common.next')}
                            </button>
                        </nav>
                    )}
                </div>
            )}
        </PageContainer>
    )
}
