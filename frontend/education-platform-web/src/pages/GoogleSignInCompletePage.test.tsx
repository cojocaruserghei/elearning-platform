import { render, screen, waitFor } from '@testing-library/react'
import { StrictMode } from 'react'
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../i18n'
import { GoogleSignInCompletePage } from './GoogleSignInCompletePage'

const refresh = vi.hoisted(() => vi.fn<() => Promise<string | null>>())

vi.mock('../lib/api-client', () => ({
    refreshAccessToken: refresh,
}))

function Landed() {
    const location = useLocation()
    return <p data-testid="landed">{location.pathname + location.search}</p>
}

function renderAt(url: string) {
    render(
        <StrictMode>
            <MemoryRouter initialEntries={[url]}>
                <Routes>
                    <Route path="/auth/google/complete" element={<GoogleSignInCompletePage />} />
                    <Route path="*" element={<Landed />} />
                </Routes>
            </MemoryRouter>
        </StrictMode>,
    )
}

// 023 contracts/ui.md: the completion page.
describe('GoogleSignInCompletePage', () => {
    beforeEach(() => {
        refresh.mockReset()
    })

    it('refreshes once and continues to the safe return path', async () => {
        refresh.mockResolvedValue('access-token')

        renderAt('/auth/google/complete?returnTo=%2Fcourses%2F1')

        expect(await screen.findByTestId('landed')).toHaveTextContent('/courses/1')
        expect(refresh).toHaveBeenCalledTimes(1)
    })

    it('ignores a return path outside the app', async () => {
        refresh.mockResolvedValue('access-token')

        renderAt('/auth/google/complete?returnTo=https%3A%2F%2Fevil.example')

        await waitFor(() => expect(screen.getByTestId('landed').textContent).toBe('/'))
    })

    it('goes to sign-in with the cancelled message when the refresh fails', async () => {
        refresh.mockResolvedValue(null)

        renderAt('/auth/google/complete?returnTo=%2Fcourses')

        expect(await screen.findByTestId('landed')).toHaveTextContent('/login?google=cancelled')
    })
})
