import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../i18n'
import i18n from 'i18next'
import { ToastProvider } from '../components/ui/Toast'
import { coursesApi } from '../features/courses/api/courses-api'
import type { Course } from '../features/courses/types'
import { enrollmentsApi } from '../features/enrollments/api/enrollments-api'
import { invitationsApi } from '../features/invitations/api/invitations-api'
import { profileApi } from '../features/profiles/api/profile-api'
import type { UserEnrollment, UserProfile } from '../features/profiles/types'
import { usersApi } from '../features/users/api/users-api'
import { ApiError } from '../lib/api-client'
import { UserProfilePage } from './UserProfilePage'

const viewer = vi.hoisted(() => ({ id: 'me', roles: ['Admin'] as string[] }))

vi.mock('../features/auth/hooks/use-current-user', () => ({
    useCurrentUser: () => ({ data: { id: viewer.id, email: 'me@example.test', displayName: 'Me', roles: viewer.roles } }),
}))

// 014 US2, US3 and contracts/profiles-ui.md, `/users/:id`.

const fullProfile: UserProfile = {
    view: 'Full',
    id: 's1',
    displayName: 'Ana Popescu',
    email: 'ana@example.test',
    avatarUrl: null,
    bio: 'Chemistry fan',
    preferredLanguage: 'ro',
    createdAt: '2026-01-10T08:00:00Z',
    roles: ['Student'],
    isActive: true,
}

const limitedProfile: UserProfile = {
    view: 'Limited',
    id: 's1',
    displayName: 'Ana Popescu',
    avatarUrl: null,
    bio: 'Chemistry fan',
}

function enrollment(overrides: Partial<UserEnrollment>): UserEnrollment {
    return {
        id: 'e1',
        courseId: 'c-own',
        status: 'Active',
        enrolledAt: '2026-02-01T08:00:00Z',
        withdrawnAt: null,
        courseTitle: 'Organic chemistry',
        courseDescription: null,
        courseStatus: 'Published',
        isBlocked: false,
        ...overrides,
    }
}

function course(overrides: Partial<Course>): Course {
    return {
        id: 'c-own',
        title: 'Organic chemistry',
        description: null,
        teacherId: 'me',
        status: 'Published',
        createdAt: '2026-01-01T00:00:00Z',
        updatedAt: '2026-01-01T00:00:00Z',
        ...overrides,
    }
}

function renderPage(profile: UserProfile | Error, enrollments: UserEnrollment[] = []) {
    const profileSpy = vi.spyOn(profileApi, 'getUserProfile')
    if (profile instanceof Error) {
        profileSpy.mockRejectedValue(profile)
    } else {
        profileSpy.mockResolvedValue(profile)
    }

    vi.spyOn(profileApi, 'getUserEnrollments').mockResolvedValue({
        items: enrollments,
        totalCount: enrollments.length,
        pageNumber: 1,
        pageSize: 10,
        totalPages: 1,
    })

    const client = new QueryClient({ defaultOptions: { queries: { retry: false } } })

    return render(
        <QueryClientProvider client={client}>
            <ToastProvider>
                <MemoryRouter initialEntries={['/users/s1']}>
                    <Routes>
                        <Route path="/users/:id" element={<UserProfilePage />} />
                    </Routes>
                </MemoryRouter>
            </ToastProvider>
        </QueryClientProvider>,
    )
}

describe('UserProfilePage', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        viewer.id = 'me'
        viewer.roles = ['Admin']
        await i18n.changeLanguage('en')
    })

    it('shows the full view, the admin actions and every enrollment to an Admin', async () => {
        renderPage(fullProfile, [
            enrollment({}),
            enrollment({ id: 'e2', courseId: 'c-other', courseTitle: 'Physics', status: 'Withdrawn', isBlocked: true, withdrawnAt: '2026-03-01T00:00:00Z' }),
        ])

        expect(await screen.findByRole('heading', { name: 'Ana Popescu' })).toBeInTheDocument()
        expect(screen.getByText('ana@example.test')).toBeInTheDocument()
        expect(screen.getByText('Română')).toBeInTheDocument()
        expect(screen.getByRole('button', { name: 'Deactivate' })).toBeInTheDocument()

        const physics = (await screen.findByRole('link', { name: 'Physics' })).closest('tr')!
        expect(within(physics).getByText('Removed')).toBeInTheDocument()
        expect(within(physics).getByRole('button', { name: /Lift block/ })).toBeInTheDocument()
        expect(screen.getByRole('button', { name: /Remove: Organic chemistry/ })).toBeInTheDocument()
    })

    it('removes the student from a course after confirmation', async () => {
        const remove = vi.spyOn(enrollmentsApi, 'removeStudent').mockResolvedValue()
        renderPage(fullProfile, [enrollment({})])

        fireEvent.click(await screen.findByRole('button', { name: /Remove: Organic chemistry/ }))
        const dialog = await screen.findByRole('dialog')
        fireEvent.click(within(dialog).getByRole('button', { name: 'Remove' }))

        await waitFor(() => expect(remove).toHaveBeenCalledWith('c-own', 's1'))
    })

    it('shows the last-admin refusal as returned', async () => {
        vi.spyOn(usersApi, 'updateUserStatus').mockRejectedValue(
            new ApiError('Conflict', 409, { title: 'Last active administrator.', detail: 'The system must keep at least one active administrator.' }),
        )
        renderPage({ ...fullProfile, roles: ['Admin'] })

        fireEvent.click(await screen.findByRole('button', { name: 'Deactivate' }))
        const dialog = await screen.findByRole('dialog')
        fireEvent.click(within(dialog).getByRole('button', { name: 'Deactivate' }))

        expect(await within(dialog).findByText(/at least one active admin/)).toBeInTheDocument()
    })

    it('shows the limited view to a teacher, with actions only on their own courses', async () => {
        viewer.roles = ['Teacher']
        vi.spyOn(coursesApi, 'getCourses').mockResolvedValue({
            items: [course({})], totalCount: 1, pageNumber: 1, pageSize: 100, totalPages: 1,
        })
        const { container } = renderPage(limitedProfile, [
            enrollment({}),
            enrollment({ id: 'e2', courseId: 'c-other', courseTitle: 'Physics' }),
        ])

        expect(await screen.findByRole('heading', { name: 'Ana Popescu' })).toBeInTheDocument()
        expect(container.textContent).not.toContain('@')
        expect(screen.queryByText('Email')).not.toBeInTheDocument()
        expect(screen.queryByRole('button', { name: 'Deactivate' })).not.toBeInTheDocument()

        expect(await screen.findByRole('button', { name: /Remove: Organic chemistry/ })).toBeInTheDocument()
        expect(screen.queryByRole('button', { name: /Remove: Physics/ })).not.toBeInTheDocument()
    })

    it('invites to another published course and explains a started course', async () => {
        viewer.roles = ['Teacher']
        vi.spyOn(coursesApi, 'getCourses').mockResolvedValue({
            items: [
                course({}),
                course({ id: 'c-next', title: 'Biochemistry' }),
                course({ id: 'c-draft', title: 'Draft course', status: 'Draft' }),
                course({ id: 'c-foreign', title: 'Foreign course', teacherId: 'someone' }),
            ],
            totalCount: 4, pageNumber: 1, pageSize: 100, totalPages: 1,
        })
        const send = vi.spyOn(invitationsApi, 'sendInvitations').mockRejectedValue(
            new ApiError('Conflict', 409, { title: 'Conflict', detail: 'Course has already started.' }),
        )
        renderPage(limitedProfile, [enrollment({})])

        const select = await screen.findByRole('combobox', { name: 'Course' })
        await waitFor(() => expect(within(select).queryByRole('option', { name: 'Organic chemistry' })).not.toBeInTheDocument())
        expect(within(select).queryByRole('option', { name: 'Draft course' })).not.toBeInTheDocument()
        expect(within(select).queryByRole('option', { name: 'Foreign course' })).not.toBeInTheDocument()

        fireEvent.change(select, { target: { value: 'c-next' } })
        fireEvent.click(screen.getByRole('button', { name: 'Send invitation' }))

        expect(await screen.findByText('This course has already started')).toBeInTheDocument()
        expect(send).toHaveBeenCalledWith('c-next', { studentIds: ['s1'], emails: [] })
        expect(screen.getByRole('combobox', { name: 'Course' })).toBeInTheDocument()
    })

    it('shows Profile not found on 404', async () => {
        viewer.roles = ['Teacher']
        vi.spyOn(coursesApi, 'getCourses').mockResolvedValue({ items: [], totalCount: 0, pageNumber: 1, pageSize: 100, totalPages: 0 })
        renderPage(new ApiError('Not Found', 404, { error: 'NotFound' }))

        expect(await screen.findByText('Profile not found')).toBeInTheDocument()
        expect(screen.getByRole('link', { name: 'Back' })).toHaveAttribute('href', '/courses')
    })
})
