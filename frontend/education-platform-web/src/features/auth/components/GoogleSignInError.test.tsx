import { render, screen } from '@testing-library/react'
import i18n from 'i18next'
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom'
import { beforeEach, describe, expect, it } from 'vitest'

import '../../../i18n'
import { GoogleSignInError } from './GoogleSignInError'

function Location() {
    const location = useLocation()
    return <p data-testid="search">{location.search}</p>
}

function renderAt(url: string) {
    render(
        <MemoryRouter initialEntries={[url]}>
            <Routes>
                <Route path="/login" element={<><GoogleSignInError /><Location /></>} />
            </Routes>
        </MemoryRouter>,
    )
}

// 023 contracts/ui.md: the failure message.
describe('GoogleSignInError', () => {
    beforeEach(async () => {
        await i18n.changeLanguage('en')
    })

    it.each([
        ['cancelled', 'auth.google.errors.cancelled'],
        ['unverified', 'auth.google.errors.unverified'],
        ['deactivated', 'auth.google.errors.deactivated'],
        ['conflict', 'auth.google.errors.conflict'],
        ['unavailable', 'auth.google.errors.unavailable'],
        ['rate-limited', 'auth.google.errors.rateLimited'],
    ])('shows the %s message and removes the code from the address', async (code, key) => {
        renderAt(`/login?returnTo=%2Fcourses&google=${code}`)

        expect(screen.getByRole('alert')).toHaveTextContent(i18n.t(key))
        expect(await screen.findByTestId('search')).toHaveTextContent('?returnTo=%2Fcourses')
        expect(screen.getByRole('alert')).toBeInTheDocument()
    })

    it('ignores an unknown code', () => {
        renderAt('/login?google=something-else')

        expect(screen.queryByRole('alert')).not.toBeInTheDocument()
    })
})
