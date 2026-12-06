import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../../../i18n'
import i18n from 'i18next'
import { ToastProvider } from '../../../components/ui/Toast'
import { profileApi } from '../api/profile-api'
import type { MyProfile } from '../types'
import { ProfileForm } from './ProfileForm'

// 014 US1 AC1, AC2 and contracts/profiles-ui.md "/settings".

const profile: MyProfile = {
    id: 'u1',
    displayName: 'Ana Popescu',
    email: 'ana@example.test',
    avatarUrl: null,
    avatarStatus: null,
    bio: null,
    preferredLanguage: null,
    createdAt: '2026-11-30T20:52:28Z',
    roles: ['Student'],
    isActive: true,
}

function renderForm(onLanguageSaved = vi.fn()) {
    const client = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
    render(
        <QueryClientProvider client={client}>
            <ToastProvider>
                <ProfileForm profile={profile} onLanguageSaved={onLanguageSaved} />
            </ToastProvider>
        </QueryClientProvider>,
    )
    return onLanguageSaved
}

describe('ProfileForm', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        await i18n.changeLanguage('en')
    })

    it('shows the email read-only and the registration date', () => {
        renderForm()

        expect(screen.getByText('ana@example.test')).toBeInTheDocument()
        expect(screen.queryByRole('textbox', { name: 'Email' })).toBeNull()
        expect(screen.getByText('November 30, 2026')).toBeInTheDocument()
    })

    it('refuses a 501st bio character without sending', async () => {
        const update = vi.spyOn(profileApi, 'updateMyProfile').mockResolvedValue()
        renderForm()

        fireEvent.change(screen.getByLabelText('About me'), { target: { value: 'b'.repeat(501) } })
        fireEvent.click(screen.getByRole('button', { name: 'Save' }))

        expect(await screen.findByText('The bio can be at most 500 characters.')).toBeInTheDocument()
        expect(screen.getByText('501 / 500')).toBeInTheDocument()
        expect(update).not.toHaveBeenCalled()
    })

    it('refuses a blank display name', () => {
        const update = vi.spyOn(profileApi, 'updateMyProfile').mockResolvedValue()
        renderForm()

        fireEvent.change(screen.getByLabelText('Display name'), { target: { value: '   ' } })
        fireEvent.click(screen.getByRole('button', { name: 'Save' }))

        expect(screen.getByText('Enter a display name.')).toBeInTheDocument()
        expect(update).not.toHaveBeenCalled()
    })

    it('saves trimmed values, shows a toast and switches the language', async () => {
        const update = vi.spyOn(profileApi, 'updateMyProfile').mockResolvedValue()
        const onLanguageSaved = renderForm()

        fireEvent.change(screen.getByLabelText('Display name'), { target: { value: '  Ana P.  ' } })
        fireEvent.change(screen.getByLabelText('About me'), { target: { value: '  Chemistry.  ' } })
        fireEvent.change(screen.getByLabelText('Preferred language'), { target: { value: 'ro' } })
        fireEvent.click(screen.getByRole('button', { name: 'Save' }))

        await waitFor(() => expect(update).toHaveBeenCalledWith({
            displayName: 'Ana P.',
            bio: 'Chemistry.',
            preferredLanguage: 'ro',
        }))
        expect(await screen.findByText('Profile saved')).toBeInTheDocument()
        expect(onLanguageSaved).toHaveBeenCalledWith('ro')
    })
})
