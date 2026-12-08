import { useId, useState, type FormEvent } from 'react'
import { Search } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate } from 'react-router-dom'

import { CATALOG_SEARCH_MAX_LENGTH, writeCatalogFilters } from '../../catalog/catalog-filters'
import { landingSignUpPath } from '../landing-links'

/** The headline, the two primary actions and the course search (024 contracts/ui.md section 1). */
export function LandingHero() {
    const { t } = useTranslation()
    const navigate = useNavigate()
    const searchId = useId()
    const [search, setSearch] = useState('')

    function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault()
        const trimmed = search.trim()

        // 020's address format, so the catalog applies the search as it is (research R6).
        navigate(trimmed ? `/catalog?${writeCatalogFilters({ search: trimmed, sort: 'next' }).toString()}` : '/catalog')
    }

    return (
        <section className="bg-gradient-to-b from-indigo-50 to-white">
            <div className="mx-auto w-full max-w-7xl px-5 py-16 text-center lg:px-8 lg:py-24">
                <h1 className="mx-auto max-w-3xl text-4xl font-bold tracking-tight text-slate-900 sm:text-5xl">
                    {t('landing.hero.title')}
                </h1>

                <p className="mx-auto mt-5 max-w-2xl text-lg text-slate-600">
                    {t('landing.hero.description')}
                </p>

                <div className="mt-8 flex flex-col items-stretch justify-center gap-3 sm:flex-row sm:items-center">
                    <Link
                        to={landingSignUpPath}
                        className="inline-flex min-h-11 items-center justify-center rounded-lg bg-indigo-600 px-6 py-3 text-sm font-semibold text-white shadow-sm transition hover:bg-indigo-700 focus:outline-none focus-visible:ring-2 focus-visible:ring-indigo-500 focus-visible:ring-offset-2"
                    >
                        {t('landing.hero.signUp')}
                    </Link>

                    <Link
                        to="/catalog"
                        className="inline-flex min-h-11 items-center justify-center rounded-lg border border-slate-300 bg-white px-6 py-3 text-sm font-semibold text-slate-800 transition hover:bg-slate-50 focus:outline-none focus-visible:ring-2 focus-visible:ring-indigo-500 focus-visible:ring-offset-2"
                    >
                        {t('landing.hero.browse')}
                    </Link>
                </div>

                <form role="search" onSubmit={handleSubmit} className="mx-auto mt-10 max-w-xl text-left">
                    <label htmlFor={searchId} className="mb-2 block text-sm font-medium text-slate-700">
                        {t('landing.search.label')}
                    </label>

                    <div className="flex gap-2">
                        <div className="relative flex-1">
                            <Search
                                size={18}
                                aria-hidden="true"
                                className="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-slate-400"
                            />
                            <input
                                id={searchId}
                                type="search"
                                value={search}
                                maxLength={CATALOG_SEARCH_MAX_LENGTH}
                                placeholder={t('landing.search.placeholder')}
                                onChange={(event) => setSearch(event.target.value)}
                                className="min-h-11 w-full rounded-lg border border-slate-300 bg-white py-2.5 pl-10 pr-3 text-sm text-slate-900 outline-none transition placeholder:text-slate-400 focus:border-indigo-500 focus-visible:ring-2 focus-visible:ring-indigo-500"
                            />
                        </div>

                        <button
                            type="submit"
                            className="min-h-11 rounded-lg bg-slate-900 px-5 text-sm font-semibold text-white transition hover:bg-slate-800 focus:outline-none focus-visible:ring-2 focus-visible:ring-indigo-500 focus-visible:ring-offset-2"
                        >
                            {t('landing.search.submit')}
                        </button>
                    </div>
                </form>
            </div>
        </section>
    )
}
