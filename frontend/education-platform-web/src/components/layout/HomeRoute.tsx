import { ProtectedRoute } from '../../features/auth/components/ProtectedRoute'
import { useCurrentUser } from '../../features/auth/hooks/use-current-user'
import { tokenStorage } from '../../features/auth/token-storage'
import { LandingFooter } from '../../features/landing/components/LandingFooter'
import { landingSignUpReturnTo } from '../../features/landing/landing-links'
import { AdminDashboardPage } from '../../pages/AdminDashboardPage'
import { DashboardPage } from '../../pages/DashboardPage'
import { LandingPage } from '../../pages/LandingPage'
import { AppLayout } from './AppLayout'
import { GuestLayout } from './GuestLayout'

/**
 * The main address (024 research R1): signed-in users get their dashboard; visitors get the landing page,
 * whose sign-up returns to the catalog (FR-007).
 */
export function HomeRoute() {
    if (tokenStorage.getAccessToken()) {
        return (
            <ProtectedRoute>
                <AppLayout>
                    <HomeDashboard />
                </AppLayout>
            </ProtectedRoute>
        )
    }

    return (
        <GuestLayout signUpReturnTo={landingSignUpReturnTo} fullWidth footer={<LandingFooter />}>
            <LandingPage />
        </GuestLayout>
    )
}

/** Admins see the platform overview (028 FR-002), everyone else the usual dashboard. */
function HomeDashboard() {
    const { data: currentUser, isPending } = useCurrentUser()

    if (isPending) {
        return <div className="mx-auto h-96 max-w-7xl animate-pulse rounded-xl bg-slate-100" />
    }

    return currentUser?.roles.includes('Admin') ? <AdminDashboardPage /> : <DashboardPage />
}
