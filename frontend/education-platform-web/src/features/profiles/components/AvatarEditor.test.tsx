import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../../../i18n'
import i18n from 'i18next'
import { ToastProvider } from '../../../components/ui/Toast'
import { ApiError } from '../../../lib/api-client'
import { profileApi } from '../api/profile-api'
import type { AvatarStatus, MyProfile } from '../types'
import { MAX_AVATAR_BYTES, checkAvatarFile } from '../profile-rules'
import { AvatarEditor } from './AvatarEditor'

// 014 US1 AC3, AC4 and contracts/profiles-ui.md "States".

function profile(avatarStatus: AvatarStatus | null, avatarUrl: string | null = null): MyProfile {
    return {
        id: 'u1',
        displayName: 'Ana Popescu',
        email: 'ana@example.test',
        avatarUrl,
        avatarStatus,
        bio: null,
        preferredLanguage: null,
        createdAt: '2026-11-30T20:52:28Z',
        roles: ['Student'],
        isActive: true,
    }
}

function renderEditor(value: MyProfile) {
    const client = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
    const view = render(
        <QueryClientProvider client={client}>
            <ToastProvider>
                <AvatarEditor profile={value} />
            </ToastProvider>
        </QueryClientProvider>,
    )
    return {
        rerender: (next: MyProfile) => view.rerender(
            <QueryClientProvider client={client}>
                <ToastProvider>
                    <AvatarEditor profile={next} />
                </ToastProvider>
            </QueryClientProvider>,
        ),
    }
}

function file(name: string, size = 10) {
    const result = new File(['x'], name)
    Object.defineProperty(result, 'size', { value: size })
    return result
}

function choose(value: File) {
    fireEvent.change(screen.getByLabelText('Upload picture'), { target: { files: [value] } })
}

describe('AvatarEditor', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        // jsdom has no HTMLDialogElement.close.
        HTMLDialogElement.prototype.close ??= function close(this: HTMLDialogElement) {
            this.removeAttribute('open')
        }
        await i18n.changeLanguage('en')
    })

    it('checks the size and extension in the browser', () => {
        expect(checkAvatarFile(file('me.JPG'))).toBeNull()
        expect(checkAvatarFile(file('me.png', MAX_AVATAR_BYTES + 1))).toBe('tooLarge')
        expect(checkAvatarFile(file('me.gif'))).toBe('type')
    })

    it('refuses a 3 MB picture without uploading', () => {
        const upload = vi.spyOn(profileApi, 'uploadAvatar')
        renderEditor(profile(null))

        choose(file('big.jpg', 3 * 1024 * 1024))

        expect(screen.getByRole('alert')).toHaveTextContent('The picture can be at most 2 MB')
        expect(upload).not.toHaveBeenCalled()
    })

    it('goes from pending to the new picture', async () => {
        const upload = vi.spyOn(profileApi, 'uploadAvatar').mockResolvedValue({ avatarStatus: 'Pending' })
        vi.spyOn(profileApi, 'getMyProfile').mockResolvedValue(profile('Pending'))
        const { rerender } = renderEditor(profile(null))

        choose(file('me.png'))
        await waitFor(() => expect(upload).toHaveBeenCalled())
        rerender(profile('Pending'))
        expect(screen.getByText('Checking your picture…')).toBeInTheDocument()

        rerender(profile('Clean', 'https://storage.test/me.webp'))
        expect(screen.queryByText('Checking your picture…')).toBeNull()
        expect(screen.getByRole('img', { name: 'Ana Popescu' })).toHaveAttribute('src', 'https://storage.test/me.webp')
    })

    it('goes from pending to rejected, keeping the old picture', () => {
        const { rerender } = renderEditor(profile('Pending', 'https://storage.test/old.webp'))

        rerender(profile('Rejected', 'https://storage.test/old.webp'))

        expect(screen.getByRole('alert')).toHaveTextContent('This file was rejected')
        expect(screen.getByRole('img', { name: 'Ana Popescu' })).toHaveAttribute('src', 'https://storage.test/old.webp')
    })

    it('shows the server reason for a mismatched file', async () => {
        vi.spyOn(profileApi, 'uploadAvatar').mockRejectedValue(
            new ApiError('bad', 400, { error: 'ContentMismatch' }))
        renderEditor(profile(null))

        choose(file('fake.png'))

        expect(await screen.findByRole('alert')).toHaveTextContent("The file isn't a picture of the type its name says.")
    })

    it('removes the picture after confirmation', async () => {
        const remove = vi.spyOn(profileApi, 'removeAvatar').mockResolvedValue()
        vi.spyOn(profileApi, 'getMyProfile').mockResolvedValue(profile(null))
        renderEditor(profile('Clean', 'https://storage.test/me.webp'))

        fireEvent.click(screen.getByRole('button', { name: 'Remove' }))
        fireEvent.click(screen.getAllByRole('button', { name: 'Remove' }).at(-1)!)

        await waitFor(() => expect(remove).toHaveBeenCalledOnce())
        expect(await screen.findByText('Picture removed')).toBeInTheDocument()
    })
})
