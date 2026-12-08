import i18n from 'i18next'
import { beforeEach, describe, expect, it } from 'vitest'

import '../../i18n'
import {
    CATALOG_SORT_NOTE_KEYS,
    EMPTY_CATALOG_FILTERS,
    hasCatalogSearch,
    readCatalogFilters,
    writeCatalogFilters,
} from './catalog-filters'

// 020 data-model.md "Frontend state" for /catalog.

describe('readCatalogFilters', () => {
    it('reads the search, the order and the page', () => {
        expect(readCatalogFilters(new URLSearchParams('search=popescu&sort=oldest&page=3'))).toEqual({
            filters: { search: 'popescu', sort: 'oldest' },
            page: 3,
        })
    })

    it('uses next session, no search and page 1 for an empty address', () => {
        expect(readCatalogFilters(new URLSearchParams())).toEqual({ filters: EMPTY_CATALOG_FILTERS, page: 1 })
    })

    it('reads an unknown order as next session and a bad page as 1', () => {
        expect(readCatalogFilters(new URLSearchParams('sort=popular&page=zero'))).toEqual({
            filters: EMPTY_CATALOG_FILTERS,
            page: 1,
        })
    })

    it('cuts the search to 200 characters', () => {
        const { filters } = readCatalogFilters(new URLSearchParams(`search=${'a'.repeat(250)}`))

        expect(filters.search).toHaveLength(200)
    })
})

describe('writeCatalogFilters', () => {
    it('writes a trimmed search, the order and a later page', () => {
        expect(writeCatalogFilters({ search: ' popescu ', sort: 'newest' }, 2).toString())
            .toBe('search=popescu&sort=newest&page=2')
    })

    it('leaves out the default order, an empty search and page 1', () => {
        expect(writeCatalogFilters({ search: '   ', sort: 'next' }).toString()).toBe('')
    })

    it('round-trips through readCatalogFilters', () => {
        const filters = { search: '100% _sure', sort: 'oldest' as const }

        expect(readCatalogFilters(writeCatalogFilters(filters, 4))).toEqual({ filters, page: 4 })
    })
})

describe('hasCatalogSearch and the order notes', () => {
    beforeEach(async () => {
        await i18n.changeLanguage('en')
    })

    it('treats a blank search as none', () => {
        expect(hasCatalogSearch({ search: '  ', sort: 'newest' })).toBe(false)
        expect(hasCatalogSearch({ search: 'alg', sort: 'next' })).toBe(true)
    })

    it('has a note for every order', () => {
        expect(i18n.t(CATALOG_SORT_NOTE_KEYS.next)).toBe('Sorted by next session, soonest first')
        expect(i18n.t(CATALOG_SORT_NOTE_KEYS.newest)).toBe('Newest courses first')
        expect(i18n.t(CATALOG_SORT_NOTE_KEYS.oldest)).toBe('Oldest courses first')
    })
})
