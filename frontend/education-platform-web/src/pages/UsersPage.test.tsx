import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../i18n'
import i18n from 'i18next'
import { usersApi } from '../features/users/api/users-api'
import type { UserSummary } from '../features/users/types'
import { UsersPage } from './UsersPage'

// 014 US2 and contracts/profiles-ui.md, `/users`.

const user: UserSummary = {
    id: 's1',
    email: 'ana@example.test',
    userName: 'ana@example.test',
    displayName: 'Ana Popescu',
    emailConfirmed: true,
    isActive: true,
    lockoutEnd: null,
    roles: ['Student'],
    avatarUrl: null,
    createdAt: '2026-01-10T08:00:00Z',
}

function renderPage() {
    const client = new QueryClient({ defaultOptions: { queries: { retry: false } } })

    return render(
        <QueryClientProvider client={client}>
            <MemoryRouter>
                <UsersPage />
            </MemoryRouter>
        </QueryClientProvider>,
    )
}

describe('UsersPage', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        await i18n.changeLanguage('en')
    })

    it('lists users with name, email, roles, status and a profile link', async () => {
        vi.spyOn(usersApi, 'listUsers').mockResolvedValue({ items: [user], page: 1, pageSize: 20, totalCount: 1, totalPages: 1 })
        renderPage()

        expect(await screen.findByRole('link', { name: 'Ana Popescu' })).toHaveAttribute('href', '/users/s1')
        expect(screen.getByText('ana@example.test')).toBeInTheDocument()
        expect(screen.getByRole('cell', { name: 'Student' })).toBeInTheDocument()
        expect(screen.getByRole('cell', { name: 'Active' })).toBeInTheDocument()
    })

    it('searches after typing stops and filters by role and status', async () => {
        const list = vi.spyOn(usersApi, 'listUsers').mockResolvedValue({ items: [], page: 1, pageSize: 20, totalCount: 0, totalPages: 0 })
        renderPage()

        expect(await screen.findByText('No users match these filters.')).toBeInTheDocument()

        fireEvent.change(screen.getByRole('searchbox'), { target: { value: 'ana' } })
        await waitFor(() => expect(list).toHaveBeenLastCalledWith(expect.objectContaining({ search: 'ana', page: 1 })))

        fireEvent.change(screen.getByRole('combobox', { name: 'Role' }), { target: { value: 'Teacher' } })
        fireEvent.change(screen.getByRole('combobox', { name: 'Status' }), { target: { value: 'inactive' } })
        await waitFor(() => expect(list).toHaveBeenLastCalledWith(
            expect.objectContaining({ search: 'ana', role: 'Teacher', status: 'inactive' }),
        ))
    })
})
