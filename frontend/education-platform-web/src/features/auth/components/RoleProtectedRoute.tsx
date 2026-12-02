import type { ReactNode } from 'react'
import { Navigate } from 'react-router-dom'

import { useCurrentUser } from '../hooks/use-current-user'
import type { UserRole } from '../../../components/layout/navigation'

interface RoleProtectedRouteProps {
    children: ReactNode
    allowedRoles: UserRole[]
}

export function RoleProtectedRoute({
                                       children,
                                       allowedRoles,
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

    if (!hasAccess) {
        return <Navigate to="/" replace />
    }

    return <>{children}</>
}
