import { render, screen } from '@testing-library/react'
import i18n from 'i18next'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it } from 'vitest'

import '../../i18n'
import { GuestLayout } from './GuestLayout'

function renderAt(url: string, props: Partial<Parameters<typeof GuestLayout>[0]> = {}) {
    return render(
        <MemoryRouter initialEntries={[url]}>
            <GuestLayout {...props}>
                <p>page</p>
            </GuestLayout>
        </MemoryRouter>,
    )
}

// 024 contracts/ui.md "GuestLayout changes".
describe('GuestLayout', () => {
    beforeEach(async () => {
        await i18n.changeLanguage('en')
    })

    it('links the logo to the landing page', () => {
        renderAt('/catalog')

        expect(screen.getByRole('link', { name: 'Education Platform' })).toHaveAttribute('href', '/')
    })

    it('returns sign-up and log-in to the current page by default', () => {
        renderAt('/catalog/c1')

        expect(screen.getByRole('link', { name: 'Sign up' })).toHaveAttribute('href', '/register?returnTo=%2Fcatalog%2Fc1')
        expect(screen.getByRole('link', { name: 'Log in' })).toHaveAttribute('href', '/login?returnTo=%2Fcatalog%2Fc1')
    })

    it('uses signUpReturnTo for sign-up only', () => {
        renderAt('/', { signUpReturnTo: '/catalog' })

        expect(screen.getByRole('link', { name: 'Sign up' })).toHaveAttribute('href', '/register?returnTo=%2Fcatalog')
        expect(screen.getByRole('link', { name: 'Log in' })).toHaveAttribute('href', '/login')
    })

    it('keeps the padding and renders no footer by default', () => {
        const { container } = renderAt('/catalog')

        expect(container.querySelector('main')).toHaveClass('px-5')
        expect(container.querySelector('footer')).toBeNull()
    })

    it('drops the padding when full width and renders the footer outside main', () => {
        const { container } = renderAt('/', { fullWidth: true, footer: <p>footer text</p> })

        const main = container.querySelector('main')
        const footer = container.querySelector('footer')

        expect(main).not.toHaveClass('px-5')
        expect(footer).toHaveTextContent('footer text')
        expect(main?.contains(footer)).toBe(false)
    })
})
