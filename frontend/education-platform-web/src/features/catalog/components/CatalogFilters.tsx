import { useEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Search } from 'lucide-react'

import {
    CATALOG_SEARCH_MAX_LENGTH,
    CATALOG_SORTS,
    type CatalogFilters as CatalogFilterValues,
} from '../catalog-filters'
import type { CatalogSortOption } from '../types'

const SEARCH_DELAY_MS = 300

interface CatalogFiltersProps {
    filters: CatalogFilterValues
    onChange: (filters: CatalogFilterValues) => void
}

/**
 * The catalog's filter bar (020 contracts/ui.md "Catalog page"): a search by title or teacher applied 300 ms
 * after the last keystroke, and the order.
 */
export function CatalogFilters({ filters, onChange }: CatalogFiltersProps) {
    const { t } = useTranslation()
    const [search, setSearch] = useState(filters.search)
    const latest = useRef({ filters, onChange })

    useEffect(() => {
        latest.current = { filters, onChange }
    })

    const [syncedSearch, setSyncedSearch] = useState(filters.search)

    // The address can change from outside (Clear search, back button): follow it.
    if (filters.search !== syncedSearch) {
        setSyncedSearch(filters.search)
        setSearch(filters.search)
    }

    useEffect(() => {
        if (search.trim() === latest.current.filters.search.trim()) {
            return
        }

        const timer = window.setTimeout(() => {
            latest.current.onChange({ ...latest.current.filters, search })
        }, SEARCH_DELAY_MS)

        return () => window.clearTimeout(timer)
    }, [search])

    return (
        <div className="flex flex-col gap-3 rounded-xl border border-slate-200 bg-white p-4 md:flex-row md:items-end">
            <label className="flex-1 space-y-1">
                <span className="text-sm font-medium text-slate-700">{t('catalog.filters.search')}</span>
                <span className="relative block">
                    <Search aria-hidden="true" className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-slate-400" />
                    <input
                        type="search"
                        value={search}
                        maxLength={CATALOG_SEARCH_MAX_LENGTH}
                        onChange={event => setSearch(event.target.value)}
                        placeholder={t('catalog.filters.searchPlaceholder')}
                        className="block w-full rounded-lg border border-slate-300 py-2 pr-3 pl-9 text-sm focus:border-blue-500 focus:ring-2 focus:ring-blue-200 focus:outline-none"
                    />
                </span>
            </label>

            <label className="space-y-1 md:w-48">
                <span className="text-sm font-medium text-slate-700">{t('catalog.sort.label')}</span>
                <select
                    value={filters.sort}
                    onChange={event => onChange({ ...filters, sort: event.target.value as CatalogSortOption })}
                    className="block w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm focus:border-blue-500 focus:ring-2 focus:ring-blue-200 focus:outline-none"
                >
                    {CATALOG_SORTS.map(sort => (
                        <option key={sort} value={sort}>{t(`catalog.sort.${sort}`)}</option>
                    ))}
                </select>
            </label>
        </div>
    )
}
