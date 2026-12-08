import type { CatalogSortOption } from './types'

// 020 data-model.md "Frontend state": the catalog's search, order and page live in the address,
// e.g. /catalog?search=popescu&sort=newest&page=2. The default order is not written.

export const CATALOG_SORTS: CatalogSortOption[] = ['next', 'newest', 'oldest']

export const DEFAULT_CATALOG_SORT: CatalogSortOption = 'next'

export const CATALOG_SEARCH_MAX_LENGTH = 200

export interface CatalogFilters {
    search: string
    sort: CatalogSortOption
}

export const EMPTY_CATALOG_FILTERS: CatalogFilters = {
    search: '',
    sort: DEFAULT_CATALOG_SORT,
}

/** The note under the heading that explains the order (020 FR-009). */
export const CATALOG_SORT_NOTE_KEYS: Record<CatalogSortOption, string> = {
    next: 'catalog.sortNote',
    newest: 'catalog.sortNoteNewest',
    oldest: 'catalog.sortNoteOldest',
}

function readSort(value: string | null): CatalogSortOption {
    return CATALOG_SORTS.find(sort => sort === value) ?? DEFAULT_CATALOG_SORT
}

function readPage(value: string | null): number {
    const page = Number(value)

    return Number.isInteger(page) && page >= 1 ? page : 1
}

/** Reads the search, order and page from the address; unknown values fall back to the defaults. */
export function readCatalogFilters(searchParams: URLSearchParams): { filters: CatalogFilters, page: number } {
    return {
        filters: {
            search: (searchParams.get('search') ?? '').slice(0, CATALOG_SEARCH_MAX_LENGTH),
            sort: readSort(searchParams.get('sort')),
        },
        page: readPage(searchParams.get('page')),
    }
}

/** Writes the search, order and page; an empty search, the default order and page 1 are left out. */
export function writeCatalogFilters(filters: CatalogFilters, page = 1): URLSearchParams {
    const searchParams = new URLSearchParams()
    const search = filters.search.trim()

    if (search) {
        searchParams.set('search', search)
    }

    if (filters.sort !== DEFAULT_CATALOG_SORT) {
        searchParams.set('sort', filters.sort)
    }

    if (page > 1) {
        searchParams.set('page', String(page))
    }

    return searchParams
}

export function hasCatalogSearch(filters: CatalogFilters): boolean {
    return Boolean(filters.search.trim())
}
