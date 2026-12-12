import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render, screen } from '@testing-library/react'
import type { ReactNode } from 'react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'

import '../../i18n'
import { currentUserApi } from '../../features/auth/api/current-user-api'
import { tokenStorage } from '../../features/auth/token-storage'
import type { TokenResponse } from '../../features/auth/types'
import { HomeRoute } from './HomeRoute'

vi.mock('../../pages/DashboardPage', () => ({
    DashboardPage: () => <p>dashboard page</p>,
}))

vi.mock('../../pages/AdminDashboardPage', () => ({
    AdminDashboardPage: () => <p>admin dashboard page</p>,
}))

vi.mock('./AppLayout', () => ({
    AppLayout: ({ children }: { children: ReactNode }) => <div data-testid="app-layout">{children}</div>,
}))

vi.mock('../../pages/LandingPage', () => ({
    LandingPage: () => <p>landing page</p>,
}))

function signIn(...roles: string[]) {
    tokenStorage.save({ accessToken: 'access-token' } as TokenResponse)
    vi.spyOn(currentUserApi, 'getCurrentUser')
        .mockResolvedValue({ id: 'u1', roles } as Awaited<ReturnType<typeof currentUserApi.getCurrentUser>>)
}

function renderHome() {
    return render(
        <QueryClientProvider client={new QueryClient()}>
            <MemoryRouter initialEntries={['/']}>
                <HomeRoute />
            </MemoryRouter>
        </QueryClientProvider>,
    )
}

// 024 research R1: the main address picks the landing page or the dashboard.
describe('HomeRoute', () => {
    afterEach(() => {
        tokenStorage.clear()
        vi.restoreAllMocks()
    })

    it.each(['Teacher', 'Student'])('shows the usual dashboard in the app layout to a %s', async role => {
        signIn(role)

        renderHome()

        expect(await screen.findByText('dashboard page')).toBeInTheDocument()
        expect(screen.getByTestId('app-layout')).toHaveTextContent(/^dashboard page$/)
        expect(screen.queryByText('landing page')).not.toBeInTheDocument()
    })

    // 028 FR-002.
    it('shows the admin dashboard to an Admin, never the usual one first', async () => {
        signIn('Admin')

        renderHome()

        expect(screen.queryByText('dashboard page')).not.toBeInTheDocument()
        expect(await screen.findByText('admin dashboard page')).toBeInTheDocument()
        expect(screen.queryByText('dashboard page')).not.toBeInTheDocument()
    })

    it('shows the landing page in the guest layout, with its footer, to a visitor', () => {
        const { container } = renderHome()

        expect(screen.getByText('landing page')).toBeInTheDocument()
        expect(screen.queryByTestId('app-layout')).not.toBeInTheDocument()
        expect(screen.getByRole('link', { name: 'Sign up' })).toHaveAttribute('href', '/register?returnTo=%2Fcatalog')
        expect(container.querySelector('footer')).toHaveTextContent(String(new Date().getFullYear()))
    })
})
