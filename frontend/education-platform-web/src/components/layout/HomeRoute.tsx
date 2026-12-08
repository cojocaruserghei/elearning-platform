import { ProtectedRoute } from '../../features/auth/components/ProtectedRoute'
import { tokenStorage } from '../../features/auth/token-storage'
import { LandingFooter } from '../../features/landing/components/LandingFooter'
import { landingSignUpReturnTo } from '../../features/landing/landing-links'
import { DashboardPage } from '../../pages/DashboardPage'
import { LandingPage } from '../../pages/LandingPage'
import { AppLayout } from './AppLayout'
import { GuestLayout } from './GuestLayout'

/**
 * The main address (024 research R1): signed-in users get their dashboard as before; visitors get the landing
 * page, whose sign-up returns to the catalog (FR-007).
 */
export function HomeRoute() {
    if (tokenStorage.getAccessToken()) {
        return (
            <ProtectedRoute>
                <AppLayout>
                    <DashboardPage />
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
