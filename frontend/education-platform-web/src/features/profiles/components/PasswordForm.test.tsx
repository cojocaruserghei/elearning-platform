import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../../../i18n'
import i18n from 'i18next'
import { ToastProvider } from '../../../components/ui/Toast'
import { ApiError } from '../../../lib/api-client'
import { profileApi } from '../api/profile-api'
import { passwordProblem } from '../profile-rules'
import { PasswordForm } from './PasswordForm'

// 014 US1 AC5, research R7.

function renderForm() {
    const client = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
    render(
        <QueryClientProvider client={client}>
            <ToastProvider>
                <PasswordForm />
            </ToastProvider>
        </QueryClientProvider>,
    )
}

function fill(current: string, next: string, confirmation = next) {
    fireEvent.change(screen.getByLabelText('Current password'), { target: { value: current } })
    fireEvent.change(screen.getByLabelText('New password'), { target: { value: next } })
    fireEvent.change(screen.getByLabelText('Confirm new password'), { target: { value: confirmation } })
    fireEvent.click(screen.getByRole('button', { name: 'Change password' }))
}

describe('PasswordForm', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        await i18n.changeLanguage('en')
    })

    it('applies the 005 password rules', () => {
        expect(passwordProblem('Short1')).toBe('length')
        expect(passwordProblem('NoDigitsHereAtAll')).toBe('digit')
        expect(passwordProblem('no-upper-case-1')).toBe('upper')
        expect(passwordProblem('NO-LOWER-CASE-1')).toBe('lower')
        expect(passwordProblem('Brand-New-Pass-2')).toBeNull()
    })

    it('refuses a mismatched confirmation without sending', () => {
        const change = vi.spyOn(profileApi, 'changePassword')
        renderForm()

        fill('Current-Pass-1', 'Brand-New-Pass-2', 'Brand-New-Pass-3')

        expect(screen.getByText("The passwords don't match.")).toBeInTheDocument()
        expect(change).not.toHaveBeenCalled()
    })

    it('shows a wrong current password next to its field', async () => {
        vi.spyOn(profileApi, 'changePassword').mockRejectedValue(
            new ApiError('bad', 400, { errors: { currentPassword: ['wrong'] }, error: 'WrongPassword' }))
        renderForm()

        fill('Not-It-Pass-1', 'Brand-New-Pass-2')

        expect(await screen.findByText('The current password is wrong')).toBeInTheDocument()
        expect(screen.getByLabelText('Current password')).toHaveAttribute('aria-invalid', 'true')
    })

    it('clears the form and says the other sessions were signed out', async () => {
        const change = vi.spyOn(profileApi, 'changePassword').mockResolvedValue()
        renderForm()

        fill('Current-Pass-1', 'Brand-New-Pass-2')

        await waitFor(() => expect(change).toHaveBeenCalledWith({
            currentPassword: 'Current-Pass-1',
            newPassword: 'Brand-New-Pass-2',
        }))
        expect(await screen.findByText('Password changed. Your other sessions were signed out.')).toBeInTheDocument()
        expect(screen.getByLabelText('New password')).toHaveValue('')
    })
})
