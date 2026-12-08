import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { act, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { useState } from 'react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import '../../../i18n'
import i18n from 'i18next'
import { coursesApi } from '../api/courses-api'
import { EMPTY_COURSE_FILTERS, toCourseListParams, type CourseFilters as CourseFilterValues } from '../course-filters'
import { useCourses } from '../hooks/use-courses'
import type { Course, GetCoursesResponse } from '../types'
import { CourseFilters } from './CourseFilters'

// 020 contracts/ui.md "Courses page": the search and the order for every role, the status and teacher
// controls for Admins only, and FR-007 (only the latest search's results).

function course(id: string, title: string): Course {
    return {
        id,
        title,
        description: null,
        teacherId: 't1',
        teacherDisplayName: 'Ana Popescu',
        status: 'Published',
        createdAt: '2026-12-01T08:00:00Z',
        updatedAt: '2026-12-01T08:00:00Z',
        coverUrl: null,
    }
}

function page(items: Course[]): GetCoursesResponse {
    return { items, totalCount: items.length, pageNumber: 1, pageSize: 10, totalPages: 1 }
}

function renderWithClient(ui: React.ReactNode) {
    const client = new QueryClient({ defaultOptions: { queries: { retry: false } } })

    return render(<QueryClientProvider client={client}>{ui}</QueryClientProvider>)
}

/** The filter bar wired to the list the way CoursesPage wires it. */
function Harness({ onChange }: { onChange?: (filters: CourseFilterValues) => void }) {
    const [filters, setFilters] = useState(EMPTY_COURSE_FILTERS)
    const { data } = useCourses({ pageNumber: 1, pageSize: 10, ...toCourseListParams(filters, false) })

    return (
        <>
            <CourseFilters
                filters={filters}
                showAdminFilters={false}
                onChange={next => {
                    onChange?.(next)
                    setFilters(next)
                }}
            />
            <ul>
                {data?.items.map(item => <li key={item.id}>{item.title}</li>)}
            </ul>
        </>
    )
}

describe('CourseFilters', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        await i18n.changeLanguage('en')
    })

    afterEach(() => {
        vi.useRealTimers()
    })

    it('shows the search and the order without the Admin controls', () => {
        renderWithClient(<CourseFilters filters={EMPTY_COURSE_FILTERS} onChange={vi.fn()} showAdminFilters={false} />)

        expect(screen.getByRole('searchbox', { name: 'Search' })).toHaveAttribute('placeholder', 'Search by title or teacher')
        expect(screen.getByRole('combobox', { name: 'Order' })).toHaveValue('newest')
        expect(screen.queryByLabelText('Status')).not.toBeInTheDocument()
        expect(screen.queryByRole('button', { name: /Teacher/ })).not.toBeInTheDocument()
    })

    it('shows the status and teacher controls to Admins', () => {
        renderWithClient(<CourseFilters filters={EMPTY_COURSE_FILTERS} onChange={vi.fn()} showAdminFilters />)

        expect(screen.getByRole('searchbox', { name: 'Search' })).toBeInTheDocument()
        expect(screen.getByLabelText('Status')).toBeInTheDocument()
        expect(screen.getByRole('button', { name: /Teacher/ })).toBeInTheDocument()
        expect(screen.getByRole('combobox', { name: 'Order' })).toBeInTheDocument()
    })

    it('sends the search 300 ms after the last keystroke', async () => {
        const onChange = vi.fn()

        renderWithClient(<CourseFilters filters={EMPTY_COURSE_FILTERS} onChange={onChange} showAdminFilters={false} />)
        vi.useFakeTimers()

        const box = screen.getByRole('searchbox', { name: 'Search' })
        fireEvent.change(box, { target: { value: 'alg' } })

        await act(async () => {
            vi.advanceTimersByTime(200)
        })
        fireEvent.change(box, { target: { value: 'algebra' } })

        await act(async () => {
            vi.advanceTimersByTime(299)
        })
        expect(onChange).not.toHaveBeenCalled()

        await act(async () => {
            vi.advanceTimersByTime(1)
        })
        expect(onChange).toHaveBeenCalledTimes(1)
        expect(onChange).toHaveBeenCalledWith({ ...EMPTY_COURSE_FILTERS, search: 'algebra' })
    })

    it('sends the chosen order', () => {
        const onChange = vi.fn()

        renderWithClient(<CourseFilters filters={EMPTY_COURSE_FILTERS} onChange={onChange} showAdminFilters={false} />)
        fireEvent.change(screen.getByRole('combobox', { name: 'Order' }), { target: { value: 'oldest' } })

        expect(onChange).toHaveBeenCalledWith({ ...EMPTY_COURSE_FILTERS, sort: 'oldest' })
    })

    it('shows only the latest search results when an earlier answer arrives late', async () => {
        let answerAlgebra: (response: GetCoursesResponse) => void = () => {}

        vi.spyOn(coursesApi, 'getCourses').mockImplementation(params => {
            if (params?.search === 'alg') {
                return new Promise(resolve => {
                    answerAlgebra = resolve
                })
            }

            if (params?.search === 'geo') {
                return Promise.resolve(page([course('c2', 'Geometry')]))
            }

            return Promise.resolve(page([course('c0', 'Everything')]))
        })

        renderWithClient(<Harness />)
        expect(await screen.findByText('Everything')).toBeInTheDocument()

        const box = screen.getByRole('searchbox', { name: 'Search' })
        fireEvent.change(box, { target: { value: 'alg' } })
        await waitFor(() => expect(coursesApi.getCourses).toHaveBeenCalledWith(expect.objectContaining({ search: 'alg' })))

        fireEvent.change(box, { target: { value: 'geo' } })
        expect(await screen.findByText('Geometry')).toBeInTheDocument()

        await act(async () => {
            answerAlgebra(page([course('c1', 'Algebra')]))
        })

        expect(screen.getByText('Geometry')).toBeInTheDocument()
        expect(screen.queryByText('Algebra')).not.toBeInTheDocument()
    })
})
