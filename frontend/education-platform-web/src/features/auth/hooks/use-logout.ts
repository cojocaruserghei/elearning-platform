import { useCallback } from 'react'
import { useNavigate } from 'react-router-dom'

import { tokenStorage } from '../token-storage'

export function useLogout() {
    const navigate = useNavigate()

    return useCallback(() => {
        tokenStorage.clear()
        navigate('/login', { replace: true })
    }, [navigate])
}
