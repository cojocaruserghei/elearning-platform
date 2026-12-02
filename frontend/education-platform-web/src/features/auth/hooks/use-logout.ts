import { useCallback } from 'react'
import { useNavigate } from 'react-router-dom'
import { queryClient } from '../../../lib/query-client'
import { tokenStorage } from '../token-storage'

export function useLogout() {
    const navigate = useNavigate()

    return useCallback(() => {
        tokenStorage.clear()
        queryClient.removeQueries()
        navigate('/login', { replace: true })
    }, [navigate])
}
