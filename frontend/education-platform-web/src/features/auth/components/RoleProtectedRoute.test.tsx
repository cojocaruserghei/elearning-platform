import { render, screen } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'

import { RoleProtectedRoute } from './RoleProtectedRoute'

const viewer = vi.hoisted(() => ({ roles: [] as string[] }))

vi.mock('../hooks/use-current-user', () => ({
    useCurrentUser: () => ({ data: { id: 'me', roles: viewer.roles }, isLoading: false, isError: false }),
}))

// 016 US4: Admins never reach the Students page, even when they also teach.
function renderStudents(roles: string[]) {
    viewer.roles = roles

    render(
        <MemoryRouter initialEntries={['/students']}>
            <Routes>
                <Route path="/" element={<p>Dashboard</p>} />
                <Route
                    path="/students"
                    element={
                        <RoleProtectedRoute allowedRoles={['Admin', 'Teacher']} deniedRoles={['Admin']}>
                            <p>Students page</p>
                        </RoleProtectedRoute>
                    }
                />
            </Routes>
        </MemoryRouter>,
    )
}

describe('RoleProtectedRoute', () => {
    it('lets a Teacher in', () => {
        renderStudents(['Teacher'])

        expect(screen.getByText('Students page')).toBeTruthy()
    })

    it('sends an Admin to the dashboard', () => {
        renderStudents(['Admin'])

        expect(screen.getByText('Dashboard')).toBeTruthy()
        expect(screen.queryByText('Students page')).toBeNull()
    })

    it('sends an Admin who also teaches to the dashboard', () => {
        renderStudents(['Teacher', 'Admin'])

        expect(screen.getByText('Dashboard')).toBeTruthy()
    })

    it('sends a user without an allowed role to the dashboard', () => {
        renderStudents(['Student'])

        expect(screen.getByText('Dashboard')).toBeTruthy()
    })
})
