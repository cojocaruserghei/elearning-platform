import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import i18n from 'i18next'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../i18n'
import { adminDashboardApi } from '../features/admin-dashboard/api/admin-dashboard-api'
import type { CourseEnrollmentStats, DashboardSummary, EnrollmentTrend } from '../features/admin-dashboard/types'
import { currentUserApi } from '../features/auth/api/current-user-api'
import { RoleProtectedRoute } from '../features/auth/components/RoleProtectedRoute'
import { ApiError } from '../lib/api-client'
import { AdminDashboardPage } from './AdminDashboardPage'

const summary: DashboardSummary = {
    courses: { draft: 3, published: 5, archived: 2, total: 10 },
    students: { enrolled: 6, notEnrolled: 4, total: 10 },
    recordings: { count: 4, totalSeconds: 7200 },
    documents: { count: 7, totalBytes: 14 * 1024 * 1024 },
    generatedAt: '2026-12-11T09:30:00Z',
}

const courseStats: CourseEnrollmentStats = {
    sizeGroups: [
        { key: 'none', minStudents: 0, maxStudents: 0, courseCount: 1 },
        { key: 'small', minStudents: 1, maxStudents: 10, courseCount: 5 },
        { key: 'medium', minStudents: 11, maxStudents: 50, courseCount: 1 },
        { key: 'large', minStudents: 51, maxStudents: null, courseCount: 1 },
    ],
    topCourses: [
        { rank: 1, courseId: 'c1', title: 'Algebra', status: 'Published', teacherDisplayName: 'Maria', enrolledStudents: 60 },
    ],
    generatedAt: '2026-12-11T09:30:01Z',
}

const trend: EnrollmentTrend = {
    range: 'Last30Days',
    timeZone: 'UTC',
    periods: [
        { periodStart: '2026-12-10', enrollments: 0, registrations: 0 },
        { periodStart: '2026-12-11', enrollments: 5, registrations: 3 },
    ],
    totals: { enrollments: 5, registrations: 3 },
    generatedAt: '2026-12-11T09:30:02Z',
}

function userWithRoles(...roles: string[]) {
    return { id: 'u1', roles } as Awaited<ReturnType<typeof currentUserApi.getCurrentUser>>
}

function renderPage() {
    const client = new QueryClient({ defaultOptions: { queries: { retry: false } } })

    return render(
        <QueryClientProvider client={client}>
            <MemoryRouter initialEntries={['/admin/dashboard']}>
                <Routes>
                    <Route path="/" element={<p>own dashboard</p>} />
                    <Route
                        path="/admin/dashboard"
                        element={
                            <RoleProtectedRoute allowedRoles={['Admin']}>
                                <AdminDashboardPage />
                            </RoleProtectedRoute>
                        }
                    />
                </Routes>
            </MemoryRouter>
        </QueryClientProvider>,
    )
}

const section = (name: string) => screen.findByRole('region', { name })

// The spec's Independent Tests and edge cases.
describe('AdminDashboardPage', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        await i18n.changeLanguage('en')
        vi.spyOn(currentUserApi, 'getCurrentUser').mockResolvedValue(userWithRoles('Admin'))
        vi.spyOn(adminDashboardApi, 'getSummary').mockResolvedValue(summary)
        vi.spyOn(adminDashboardApi, 'getCourseEnrollmentStats').mockResolvedValue(courseStats)
        vi.spyOn(adminDashboardApi, 'getEnrollmentTrend').mockResolvedValue(trend)
    })

    it('shows every figure', async () => {
        renderPage()

        const figures = await section('Key figures')
        await within(figures).findByText('Enrolled students')
        expect(within(figures).getAllByRole('definition').map(figure => figure.textContent)).toEqual([
            '6of 10 active students',
            '4of 10 active students',
            '2 h 0 minacross 4 recordings',
            '714\u00a0MB in total',
        ])
        expect(within(await section('Courses by status')).getByText('10 courses in total')).toBeInTheDocument()
        expect(within(await section('Courses by enrolled students')).getByRole('img')).toBeInTheDocument()
        expect(within(await section('Top 5 courses')).getByRole('link', { name: 'Algebra' })).toBeInTheDocument()
        expect(within(await section('Enrollments and registrations')).getAllByRole('listitem')).toHaveLength(2)
        expect(screen.getByText(/^Data loaded at Dec 11, 2026/)).toBeInTheDocument()
    })

    it('shows zeros and empty messages on an empty platform', async () => {
        vi.mocked(adminDashboardApi.getSummary).mockResolvedValue({
            ...summary,
            courses: { draft: 0, published: 0, archived: 0, total: 0 },
            students: { enrolled: 0, notEnrolled: 0, total: 0 },
            recordings: { count: 0, totalSeconds: 0 },
            documents: { count: 0, totalBytes: 0 },
        })
        vi.mocked(adminDashboardApi.getCourseEnrollmentStats).mockResolvedValue({
            ...courseStats,
            sizeGroups: courseStats.sizeGroups.map(group => ({ ...group, courseCount: 0 })),
            topCourses: [],
        })
        vi.mocked(adminDashboardApi.getEnrollmentTrend).mockResolvedValue({
            ...trend,
            totals: { enrollments: 0, registrations: 0 },
        })
        renderPage()

        expect(await screen.findByText('No courses yet')).toBeInTheDocument()
        expect(screen.getByText('0 h 0 min')).toBeInTheDocument()
        expect(screen.getByText('No recordings yet')).toBeInTheDocument()
        expect(screen.getByText('No documents yet')).toBeInTheDocument()
        expect(await screen.findByText('No published or archived courses yet')).toBeInTheDocument()
        expect(screen.getByText('No enrollments yet')).toBeInTheDocument()
        expect(await screen.findByText('No enrollments or registrations in this period')).toBeInTheDocument()
    })

    it('keeps the other sections when one fails, and loads it again', async () => {
        vi.mocked(adminDashboardApi.getEnrollmentTrend).mockRejectedValueOnce(new ApiError('failed', 500))
        renderPage()

        const trendSection = await section('Enrollments and registrations')
        expect(await within(trendSection).findByRole('alert')).toBeInTheDocument()
        expect(await screen.findByRole('link', { name: 'Algebra' })).toBeInTheDocument()
        expect(screen.getAllByRole('alert')).toHaveLength(1)

        fireEvent.click(within(trendSection).getByRole('button', { name: 'Try again' }))

        expect(await within(trendSection).findByText('Student registrations')).toBeInTheDocument()
        expect(screen.queryByRole('alert')).not.toBeInTheDocument()
    })

    it('reads only the trend again for another range', async () => {
        renderPage()
        await screen.findByText('Student registrations')
        expect(screen.getByRole('button', { name: 'Last 30 days' })).toHaveAttribute('aria-pressed', 'true')

        fireEvent.click(screen.getByRole('button', { name: 'Last 12 months' }))

        await waitFor(() => expect(adminDashboardApi.getEnrollmentTrend)
            .toHaveBeenLastCalledWith('Last12Months', expect.any(String)))
        expect(screen.getByRole('button', { name: 'Last 12 months' })).toHaveAttribute('aria-pressed', 'true')
        expect(adminDashboardApi.getSummary).toHaveBeenCalledOnce()
        expect(adminDashboardApi.getCourseEnrollmentStats).toHaveBeenCalledOnce()
    })

    it('reads everything again on refresh', async () => {
        renderPage()
        await screen.findByText('Student registrations')
        const refresh = screen.getByRole('button', { name: 'Refresh' })
        await waitFor(() => expect(refresh).toBeEnabled())

        fireEvent.click(refresh)

        await waitFor(() => expect(adminDashboardApi.getSummary).toHaveBeenCalledTimes(2))
        expect(adminDashboardApi.getCourseEnrollmentStats).toHaveBeenCalledTimes(2)
        expect(adminDashboardApi.getEnrollmentTrend).toHaveBeenCalledTimes(2)
    })

    it('leaves the page when the Admin role was removed', async () => {
        vi.mocked(currentUserApi.getCurrentUser)
            .mockResolvedValueOnce(userWithRoles('Admin'))
            .mockResolvedValue(userWithRoles('Teacher'))
        vi.mocked(adminDashboardApi.getSummary).mockRejectedValue(new ApiError('forbidden', 403))
        renderPage()

        expect(await screen.findByText('own dashboard')).toBeInTheDocument()
    })

    it('shows the error, and does not loop, when an Admin is refused', async () => {
        vi.mocked(adminDashboardApi.getSummary).mockRejectedValue(new ApiError('forbidden', 403))
        renderPage()

        await waitFor(() => expect(currentUserApi.getCurrentUser).toHaveBeenCalledTimes(2))
        expect(await screen.findAllByRole('alert')).toHaveLength(2)
        expect(currentUserApi.getCurrentUser).toHaveBeenCalledTimes(2)
        expect(adminDashboardApi.getSummary).toHaveBeenCalledOnce()
    })
})
