import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import '../i18n'
import i18n from 'i18next'
import { studentsApi } from '../features/students/api/students-api'
import type { MyStudentsResponse, TeacherStudent } from '../features/students/types'
import { ApiError } from '../lib/api-client'
import { StudentsPage } from './StudentsPage'

// 018 US4 and contracts/ui.md "StudentsPage".

const ion: TeacherStudent = {
    studentId: 's1',
    displayName: 'Ion Rusu',
    email: null,
    avatarUrl: null,
    isActive: false,
    firstEnrolledAt: '2026-09-01T08:00:00Z',
    courses: [
        {
            courseId: 'c1',
            courseTitle: 'Algebra I',
            courseStatus: 'Published',
            enrollmentStatus: 'Active',
            enrolledAt: '2026-10-01T08:00:00Z',
            withdrawnAt: null,
            wasRemoved: false,
        },
        {
            courseId: 'c2',
            courseTitle: 'Geometry',
            courseStatus: 'Archived',
            enrollmentStatus: 'Withdrawn',
            enrolledAt: '2026-09-01T08:00:00Z',
            withdrawnAt: '2026-11-02T10:00:00Z',
            wasRemoved: true,
        },
    ],
}

function response(items: TeacherStudent[], overrides: Partial<MyStudentsResponse> = {}): MyStudentsResponse {
    return {
        items,
        courses: [
            { courseId: 'c1', title: 'Algebra I', status: 'Published' },
            { courseId: 'c2', title: 'Geometry', status: 'Archived' },
        ],
        page: 1,
        pageSize: 20,
        totalCount: items.length,
        totalPages: 1,
        ...overrides,
    }
}

function renderPage() {
    const client = new QueryClient({ defaultOptions: { queries: { retry: false } } })

    render(
        <QueryClientProvider client={client}>
            <MemoryRouter>
                <StudentsPage />
            </MemoryRouter>
        </QueryClientProvider>,
    )
}

describe('StudentsPage', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        await i18n.changeLanguage('en')
    })

    afterEach(() => {
        vi.useRealTimers()
    })

    it('shows each student with a profile link, status and course chips, and no actions', async () => {
        vi.spyOn(studentsApi, 'list').mockResolvedValue(response([ion]))

        renderPage()

        expect(screen.getByTestId('students-skeleton')).toBeInTheDocument()
        expect(await screen.findByRole('link', { name: 'Ion Rusu' })).toHaveAttribute('href', '/users/s1')
        expect(screen.getByText('Inactive')).toBeInTheDocument()
        expect(screen.getByText(/^Since /)).toBeInTheDocument()

        const chips = within(screen.getByRole('list', { name: 'Courses' })).getAllByRole('listitem')
        expect(chips[0]).toHaveTextContent('Algebra I')
        expect(chips[0]).toHaveTextContent('Enrolled')
        expect(chips[1]).toHaveTextContent('Geometry')
        expect(chips[1]).toHaveTextContent('Left')
        expect(chips[1]).toHaveTextContent('removed by you')
        expect(chips[1]).toHaveTextContent('Archived')

        const row = screen.getByRole('link', { name: 'Ion Rusu' }).closest('li')!
        expect(within(row).queryByRole('button')).not.toBeInTheDocument()
    })

    it('marks archived courses in the course filter', async () => {
        vi.spyOn(studentsApi, 'list').mockResolvedValue(response([ion]))

        renderPage()

        await screen.findByRole('link', { name: 'Ion Rusu' })
        expect(screen.getByRole('option', { name: 'Geometry (archived)' })).toBeInTheDocument()
    })

    it('sends the course and status filters and goes back to page 1', async () => {
        const list = vi.spyOn(studentsApi, 'list').mockResolvedValue(response([ion], { totalCount: 41, totalPages: 3 }))

        renderPage()

        await screen.findByRole('link', { name: 'Ion Rusu' })
        fireEvent.click(screen.getByRole('button', { name: 'Next' }))
        await waitFor(() => expect(list).toHaveBeenLastCalledWith(expect.objectContaining({ page: 2 })))

        fireEvent.change(screen.getByLabelText('Course'), { target: { value: 'c2' } })
        await waitFor(() => expect(list).toHaveBeenLastCalledWith(expect.objectContaining({ courseId: 'c2', page: 1 })))

        fireEvent.change(screen.getByLabelText('Status'), { target: { value: 'left' } })
        await waitFor(() => expect(list).toHaveBeenLastCalledWith(
            expect.objectContaining({ courseId: 'c2', status: 'left', page: 1 }),
        ))
    })

    it('debounces the search', async () => {
        const list = vi.spyOn(studentsApi, 'list').mockResolvedValue(response([ion]))

        renderPage()

        await screen.findByRole('link', { name: 'Ion Rusu' })
        vi.useFakeTimers()
        fireEvent.change(screen.getByLabelText('Search students'), { target: { value: '  ion ' } })
        expect(list).not.toHaveBeenCalledWith(expect.objectContaining({ search: 'ion' }))

        await act(async () => {
            vi.advanceTimersByTime(300)
        })
        vi.useRealTimers()

        await waitFor(() => expect(list).toHaveBeenLastCalledWith(expect.objectContaining({ search: 'ion', page: 1 })))
    })

    it('says there are no students yet, with a link to My courses', async () => {
        vi.spyOn(studentsApi, 'list').mockResolvedValue(response([], { courses: [] }))

        renderPage()

        expect(await screen.findByText('No students yet')).toBeInTheDocument()
        expect(screen.getByRole('link', { name: 'My courses' })).toHaveAttribute('href', '/courses')
    })

    it('says no student matches and clears the filters', async () => {
        const list = vi.spyOn(studentsApi, 'list')
            .mockResolvedValueOnce(response([ion]))
            .mockResolvedValue(response([]))

        renderPage()

        await screen.findByRole('link', { name: 'Ion Rusu' })
        fireEvent.change(screen.getByLabelText('Status'), { target: { value: 'left' } })
        expect(await screen.findByText('No student matches these filters')).toBeInTheDocument()

        list.mockResolvedValue(response([ion]))
        const clear = screen.getAllByRole('button', { name: 'Clear filters' })
        fireEvent.click(clear[clear.length - 1])

        await waitFor(() => expect(list).toHaveBeenLastCalledWith(expect.objectContaining({ status: 'all', page: 1 })))
        expect(await screen.findByRole('link', { name: 'Ion Rusu' })).toBeInTheDocument()
    })

    it('shows an error with Try again', async () => {
        const list = vi.spyOn(studentsApi, 'list').mockRejectedValueOnce(new ApiError('x', 500))

        renderPage()

        expect(await screen.findByText("Your students couldn't be loaded.")).toBeInTheDocument()
        list.mockResolvedValue(response([ion]))
        fireEvent.click(screen.getByRole('button', { name: 'Try again' }))
        expect(await screen.findByRole('link', { name: 'Ion Rusu' })).toBeInTheDocument()
    })
})
