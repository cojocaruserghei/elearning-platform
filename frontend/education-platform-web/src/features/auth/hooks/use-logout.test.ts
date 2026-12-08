import { renderHook } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import { queryClient } from '../../../lib/query-client'
import { tokenStorage } from '../token-storage'
import type { TokenResponse } from '../types'
import { useLogout } from './use-logout'

const navigate = vi.hoisted(() => vi.fn())
const logout = vi.hoisted(() => vi.fn())

vi.mock('react-router-dom', () => ({
    useNavigate: () => navigate,
}))

vi.mock('../api/auth-api', () => ({
    authApi: { logout },
}))

// 024 research R5: signing out ends on the landing page.
describe('useLogout', () => {
    beforeEach(() => {
        navigate.mockReset()
        logout.mockReset()
        tokenStorage.save({ accessToken: 'access-token' } as TokenResponse)
        queryClient.setQueryData(['cached'], 'value')
    })

    it('clears the session and goes to the landing page', async () => {
        logout.mockResolvedValue(undefined)
        const { result } = renderHook(() => useLogout())

        await result.current()

        expect(tokenStorage.getAccessToken()).toBeNull()
        expect(queryClient.getQueryData(['cached'])).toBeUndefined()
        expect(navigate).toHaveBeenCalledWith('/', { replace: true })
    })

    it('still signs out on this device when the server call fails', async () => {
        logout.mockRejectedValue(new Error('offline'))
        const { result } = renderHook(() => useLogout())

        await result.current()

        expect(tokenStorage.getAccessToken()).toBeNull()
        expect(navigate).toHaveBeenCalledWith('/', { replace: true })
    })
})
