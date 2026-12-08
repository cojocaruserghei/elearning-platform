import { useCallback } from 'react'
import { useNavigate } from 'react-router-dom'
import { queryClient } from '../../../lib/query-client'
import { authApi } from '../api/auth-api'
import { tokenStorage } from '../token-storage'

export function useLogout() {
    const navigate = useNavigate()

    return useCallback(async () => {
        try {
            // Revokes the refresh token server-side; signing out locally must not wait on a failure here.
            await authApi.logout()
        } catch {
            // The session still ends on this device; the refresh token expires on its own.
        }

        tokenStorage.clear()
        queryClient.removeQueries()
        // 024: signed out, the main address shows the landing page.
        navigate('/', { replace: true })
    }, [navigate])
}
