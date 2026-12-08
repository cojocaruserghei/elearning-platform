import { render, screen } from '@testing-library/react'
import type { ReactNode } from 'react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'

import '../../i18n'
import { tokenStorage } from '../../features/auth/token-storage'
import type { TokenResponse } from '../../features/auth/types'
import { HomeRoute } from './HomeRoute'

vi.mock('../../pages/DashboardPage', () => ({
    DashboardPage: () => <p>dashboard page</p>,
}))

vi.mock('./AppLayout', () => ({
    AppLayout: ({ children }: { children: ReactNode }) => <div data-testid="app-layout">{children}</div>,
}))

vi.mock('../../pages/LandingPage', () => ({
    LandingPage: () => <p>landing page</p>,
}))

function renderHome() {
    return render(
        <MemoryRouter initialEntries={['/']}>
            <HomeRoute />
        </MemoryRouter>,
    )
}

// 024 research R1: the main address picks the landing page or the dashboard.
describe('HomeRoute', () => {
    afterEach(() => {
        tokenStorage.clear()
    })

    it('shows the dashboard in the app layout to a signed-in user', () => {
        tokenStorage.save({ accessToken: 'access-token' } as TokenResponse)

        renderHome()

        expect(screen.getByTestId('app-layout')).toHaveTextContent('dashboard page')
        expect(screen.queryByText('landing page')).not.toBeInTheDocument()
    })

    it('shows the landing page in the guest layout, with its footer, to a visitor', () => {
        const { container } = renderHome()

        expect(screen.getByText('landing page')).toBeInTheDocument()
        expect(screen.queryByTestId('app-layout')).not.toBeInTheDocument()
        expect(screen.getByRole('link', { name: 'Sign up' })).toHaveAttribute('href', '/register?returnTo=%2Fcatalog')
        expect(container.querySelector('footer')).toHaveTextContent(String(new Date().getFullYear()))
    })
})
