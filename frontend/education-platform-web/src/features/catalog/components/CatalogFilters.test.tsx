import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { act, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import '../../../i18n'
import i18n from 'i18next'
import { catalogApi } from '../api/catalog-api'
import { CATALOG_SORT_NOTE_KEYS, EMPTY_CATALOG_FILTERS } from '../catalog-filters'
import { useCatalogCourses } from '../hooks/use-catalog-courses'
import type { CatalogCourseItem, CatalogCourseList } from '../types'
import { CatalogFilters } from './CatalogFilters'

// 020 contracts/ui.md "Catalog page": the 300 ms wait, the order and its note, and FR-007.

function item(id: string, title: string): CatalogCourseItem {
    return {
        id,
        title,
        excerpt: null,
        teacherDisplayName: 'Ana Popescu',
        nextSessionStartsAt: null,
        upcomingSessionCount: 0,
        coverUrl: null,
    }
}

function list(items: CatalogCourseItem[]): CatalogCourseList {
    return { items, totalCount: items.length, pageNumber: 1, pageSize: 12, totalPages: 1 }
}

/** The filter bar wired to the list and the order note the way CatalogPage wires them. */
function Harness() {
    const { t } = useTranslation()
    const [filters, setFilters] = useState(EMPTY_CATALOG_FILTERS)
    const { data } = useCatalogCourses({
        page: 1,
        pageSize: 12,
        search: filters.search.trim() || undefined,
        sort: filters.sort === 'next' ? undefined : filters.sort,
    })

    return (
        <>
            <CatalogFilters filters={filters} onChange={setFilters} />
            <p>{t(CATALOG_SORT_NOTE_KEYS[filters.sort])}</p>
            <ul>
                {data?.items.map(course => <li key={course.id}>{course.title}</li>)}
            </ul>
        </>
    )
}

function renderHarness() {
    const client = new QueryClient({ defaultOptions: { queries: { retry: false } } })

    return render(<QueryClientProvider client={client}><Harness /></QueryClientProvider>)
}

describe('CatalogFilters', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        await i18n.changeLanguage('en')
    })

    afterEach(() => {
        vi.useRealTimers()
    })

    it('labels the search and the order, with next session first', () => {
        render(<CatalogFilters filters={EMPTY_CATALOG_FILTERS} onChange={vi.fn()} />)

        expect(screen.getByRole('searchbox', { name: 'Search' })).toHaveAttribute('placeholder', 'Search by title or teacher')

        const order = screen.getByRole('combobox', { name: 'Order' })
        expect(order).toHaveValue('next')
        expect(Array.from((order as HTMLSelectElement).options, option => option.text))
            .toEqual(['Next session', 'Newest first', 'Oldest first'])
    })

    it('sends the search 300 ms after the last keystroke', async () => {
        const onChange = vi.fn()

        render(<CatalogFilters filters={EMPTY_CATALOG_FILTERS} onChange={onChange} />)
        vi.useFakeTimers()

        fireEvent.change(screen.getByRole('searchbox', { name: 'Search' }), { target: { value: 'popescu' } })

        await act(async () => {
            vi.advanceTimersByTime(299)
        })
        expect(onChange).not.toHaveBeenCalled()

        await act(async () => {
            vi.advanceTimersByTime(1)
        })
        expect(onChange).toHaveBeenCalledWith({ search: 'popescu', sort: 'next' })
    })

    it('changes the order and the note follows it', async () => {
        const getCourses = vi.spyOn(catalogApi, 'getCatalogCourses').mockResolvedValue(list([item('c1', 'Algebra')]))

        renderHarness()

        expect(screen.getByText('Sorted by next session, soonest first')).toBeInTheDocument()

        fireEvent.change(screen.getByRole('combobox', { name: 'Order' }), { target: { value: 'oldest' } })

        expect(screen.getByText('Oldest courses first')).toBeInTheDocument()
        await waitFor(() => expect(getCourses).toHaveBeenLastCalledWith(expect.objectContaining({ sort: 'oldest' })))
    })

    it('shows only the latest search results when an earlier answer arrives late', async () => {
        let answerAlgebra: (response: CatalogCourseList) => void = () => {}

        vi.spyOn(catalogApi, 'getCatalogCourses').mockImplementation(params => {
            if (params.search === 'alg') {
                return new Promise(resolve => {
                    answerAlgebra = resolve
                })
            }

            if (params.search === 'geo') {
                return Promise.resolve(list([item('c2', 'Geometry')]))
            }

            return Promise.resolve(list([item('c0', 'Everything')]))
        })

        renderHarness()
        expect(await screen.findByText('Everything')).toBeInTheDocument()

        const box = screen.getByRole('searchbox', { name: 'Search' })
        fireEvent.change(box, { target: { value: 'alg' } })
        await waitFor(() => expect(catalogApi.getCatalogCourses).toHaveBeenCalledWith(expect.objectContaining({ search: 'alg' })))

        fireEvent.change(box, { target: { value: 'geo' } })
        expect(await screen.findByText('Geometry')).toBeInTheDocument()

        await act(async () => {
            answerAlgebra(list([item('c1', 'Algebra')]))
        })

        expect(screen.getByText('Geometry')).toBeInTheDocument()
        expect(screen.queryByText('Algebra')).not.toBeInTheDocument()
    })
})
