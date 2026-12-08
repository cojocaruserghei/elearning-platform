import { fireEvent, render, screen } from '@testing-library/react'
import i18n from 'i18next'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../../../i18n'
import { GoogleSignInButton } from './GoogleSignInButton'

const state = vi.hoisted(() => ({
    providers: { data: { providers: ['Google'] } } as { data?: { providers: string[] } },
    googleHost: true,
}))

vi.mock('../hooks/use-external-providers', () => ({
    useExternalProviders: () => state.providers,
}))

vi.mock('../google-host', async (importOriginal) => ({
    ...await importOriginal<typeof import('../google-host')>(),
    isGoogleSignInHost: () => state.googleHost,
}))

// 023 contracts/ui.md GoogleSignInButton.
describe('GoogleSignInButton', () => {
    beforeEach(async () => {
        state.providers = { data: { providers: ['Google'] } }
        state.googleHost = true
        await i18n.changeLanguage('ro')
    })

    it('links to the start step with from, returnTo and the language', () => {
        render(<GoogleSignInButton from="register" returnTo="/courses/1" />)

        const link = screen.getByRole('link', { name: i18n.t('auth.google.continue') })
        const url = new URL(link.getAttribute('href')!, 'http://localhost')

        expect(url.pathname).toBe('/api/identity/google/start')
        expect(url.searchParams.get('from')).toBe('register')
        expect(url.searchParams.get('returnTo')).toBe('/courses/1')
        expect(url.searchParams.get('language')).toBe('ro')
        expect(screen.getByText(i18n.t('auth.google.or'))).toBeInTheDocument()
    })

    it.each([
        ['no providers', () => { state.providers = { data: { providers: [] } } }],
        ['still loading or failed', () => { state.providers = {} }],
        ['a bare IP address', () => { state.googleHost = false }],
    ])('is hidden with %s', (_, arrange) => {
        arrange()

        const { container } = render(<GoogleSignInButton from="login" returnTo="/" />)

        expect(container).toBeEmptyDOMElement()
    })

    it('shows the working state after a press and ignores further presses until the page shows again', () => {
        render(<GoogleSignInButton from="login" returnTo="/" />)
        const link = screen.getByRole('link')
        link.addEventListener('click', (event) => event.preventDefault(), { once: true })

        fireEvent.click(link)

        expect(link).toHaveAttribute('aria-busy', 'true')
        expect(link).toHaveAttribute('aria-disabled', 'true')
        expect(link).toHaveTextContent(i18n.t('auth.google.connecting'))

        const second = new MouseEvent('click', { bubbles: true, cancelable: true })
        link.dispatchEvent(second)
        expect(second.defaultPrevented).toBe(true)

        fireEvent(window, new Event('pageshow'))

        expect(link).toHaveAttribute('aria-busy', 'false')
        expect(link).toHaveTextContent(i18n.t('auth.google.continue'))
    })
})
