import type { ReactNode } from 'react'
import { Navigate } from 'react-router-dom'

import { useCurrentUser } from '../hooks/use-current-user'
import type { UserRole } from '../../../components/layout/navigation'

interface RoleProtectedRouteProps {
    children: ReactNode
    allowedRoles: UserRole[]
    // 016 US4: a user holding any of these roles goes to the dashboard, whatever else they hold.
    deniedRoles?: UserRole[]
}

export function RoleProtectedRoute({
                                       children,
                                       allowedRoles,
                                       deniedRoles = [],
                                   }: RoleProtectedRouteProps) {
    const { data: currentUser, isLoading, isError } = useCurrentUser()

    if (isLoading) {
        return null
    }

    if (isError || !currentUser) {
        return <Navigate to="/login" replace />
    }

    const hasAccess = currentUser.roles.some(role =>
        allowedRoles.includes(role as UserRole),
    )

    const isDenied = currentUser.roles.some(role =>
        deniedRoles.includes(role as UserRole),
    )

    if (!hasAccess || isDenied) {
        return <Navigate to="/" replace />
    }

    return <>{children}</>
}
