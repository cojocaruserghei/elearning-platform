
import type { ReactNode } from 'react'
import { Navigate } from 'react-router-dom'

import { tokenStorage } from '../token-storage'

interface ProtectedRouteProps {
    children: ReactNode
}

export function ProtectedRoute({ children }: ProtectedRouteProps) {
    const accessToken = tokenStorage.getAccessToken()

    if (!accessToken) {
        return <Navigate to="/login" replace />
    }

    return <>{children}</>
}
