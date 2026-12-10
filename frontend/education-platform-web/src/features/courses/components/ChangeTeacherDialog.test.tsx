import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../../../i18n'
import i18n from 'i18next'
import { ToastProvider } from '../../../components/ui/Toast'
import { ApiError } from '../../../lib/api-client'
import { usersApi } from '../../users/api/users-api'
import { coursesApi } from '../api/courses-api'
import type { Course } from '../types'
import { ChangeTeacherDialog } from './ChangeTeacherDialog'

// 027 US1: pick another teacher, see clashes as a warning, confirm; refusals stay in the dialog.

const course: Course = {
    id: 'c1',
    title: 'Algebra',
    description: null,
    teacherId: 't1',
    teacherDisplayName: 'Ana Popescu',
    teacherIsActive: true,
    status: 'Published',
    createdAt: '2026-12-01T08:00:00Z',
    updatedAt: '2026-12-01T08:00:00Z',
    coverUrl: null,
}

function renderDialog(onClose = vi.fn()) {
    const client = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })

    render(
        <QueryClientProvider client={client}>
            <ToastProvider>
                <ChangeTeacherDialog open course={course} onClose={onClose} />
            </ToastProvider>
        </QueryClientProvider>,
    )

    return onClose
}

describe('ChangeTeacherDialog', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        await i18n.changeLanguage('en')
        vi.spyOn(usersApi, 'listTeachers').mockResolvedValue({
            items: [
                { id: 't1', displayName: 'Ana Popescu' },
                { id: 't2', displayName: 'Ion Rusu' },
            ],
            totalCount: 2,
            pageNumber: 1,
            pageSize: 20,
            totalPages: 1,
        })
    })

    it('shows the current teacher as current and not selectable', async () => {
        renderDialog()

        const current = await screen.findByRole('button', { name: /Ana Popescu/ })
        expect(current).toBeDisabled()
        expect(current).toHaveTextContent('(current)')
    })

    it('changes the teacher and closes when there are no clashes', async () => {
        vi.spyOn(coursesApi, 'getCourseTeacherClashes').mockResolvedValue({ items: [] })
        const reassign = vi.spyOn(coursesApi, 'reassignCourseTeacher').mockResolvedValue({ ...course, teacherId: 't2' })
        const onClose = renderDialog()

        fireEvent.click(await screen.findByRole('button', { name: /Ion Rusu/ }))
        const confirm = screen.getByRole('button', { name: 'Change teacher' })
        await waitFor(() => expect(confirm).toBeEnabled())
        fireEvent.click(confirm)

        await waitFor(() => expect(reassign).toHaveBeenCalledWith('c1', 't2'))
        await waitFor(() => expect(onClose).toHaveBeenCalled())
    })

    it('warns about clashes but still allows the change', async () => {
        vi.spyOn(coursesApi, 'getCourseTeacherClashes').mockResolvedValue({
            items: [{
                session: { id: 's1', title: 'Week 3', startsAt: '2026-12-14T10:00:00Z', endsAt: '2026-12-14T11:00:00Z' },
                clashingSession: {
                    id: 's2',
                    title: 'Lab 2',
                    startsAt: '2026-12-14T10:30:00Z',
                    endsAt: '2026-12-14T12:00:00Z',
                    status: 'Scheduled',
                    courseId: 'c2',
                    courseTitle: 'Physics',
                },
            }],
        })
        renderDialog()

        fireEvent.click(await screen.findByRole('button', { name: /Ion Rusu/ }))

        const alert = await screen.findByRole('alert')
        expect(alert).toHaveTextContent('Ion Rusu has 1 session at the same time as this course.')
        expect(alert).toHaveTextContent(/Week 3 .* overlaps Lab 2 in Physics/)
        expect(screen.getByRole('button', { name: 'Change teacher' })).toBeEnabled()
    })

    it('shows the live-session refusal inside the dialog', async () => {
        vi.spyOn(coursesApi, 'getCourseTeacherClashes').mockResolvedValue({ items: [] })
        vi.spyOn(coursesApi, 'reassignCourseTeacher').mockRejectedValue(
            new ApiError('conflict', 409, { title: 'Conflict', detail: 'Complete the live session before changing the teacher.' }),
        )
        const onClose = renderDialog()

        fireEvent.click(await screen.findByRole('button', { name: /Ion Rusu/ }))
        const confirm = screen.getByRole('button', { name: 'Change teacher' })
        await waitFor(() => expect(confirm).toBeEnabled())
        fireEvent.click(confirm)

        expect(await screen.findByText('End the live session first.')).toBeInTheDocument()
        expect(onClose).not.toHaveBeenCalled()
    })
})
