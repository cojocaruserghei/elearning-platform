import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../../../i18n'
import i18n from 'i18next'
import { ToastProvider } from '../../../components/ui/Toast'
import { ApiError } from '../../../lib/api-client'
import { materialsApi } from '../api/materials-api'
import type { Material, MaterialsResponse } from '../types'
import { MaterialsTab } from './MaterialsTab'

// 012 US1 and contracts/course-content-ui.md, Materials staff.

function material(overrides: Partial<Material>): Material {
    return {
        id: 'm1',
        title: null,
        description: null,
        fileName: 'week1.pdf',
        contentType: 'application/pdf',
        sizeBytes: 2 * 1024 * 1024,
        scanStatus: 'Clean',
        uploadedAt: '2026-12-06T09:00:00Z',
        ...overrides,
    }
}

function renderTab(response: MaterialsResponse, status: 'Draft' | 'Published' | 'Archived' = 'Published') {
    vi.spyOn(materialsApi, 'getMaterials').mockResolvedValue(response)
    const client = new QueryClient({ defaultOptions: { queries: { retry: false } } })

    return render(
        <QueryClientProvider client={client}>
            <ToastProvider>
                <MaterialsTab courseId="c1" courseStatus={status} />
            </ToastProvider>
        </QueryClientProvider>,
    )
}

const usage = { usedBytes: 120 * 1024 * 1024, quotaBytes: 1024 ** 3 }

describe('MaterialsTab', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        await i18n.changeLanguage('en')
    })

    it('shows the usage, the empty state and the drop zone', async () => {
        renderTab({ materials: [], usage })

        expect(await screen.findByText('No materials yet')).toBeInTheDocument()
        expect(screen.getByText('120 MB of 1 GB used')).toBeInTheDocument()
        expect(screen.getByRole('progressbar', { name: 'Storage' })).toHaveAttribute('aria-valuenow', '12')
        expect(screen.getByRole('button', { name: /Drop files here.*up to 25 MB each.*904\sMB left/ })).toBeInTheDocument()
    })

    it('shows Scanning and Rejected badges, and Download only for Clean files', async () => {
        renderTab({
            materials: [
                material({ id: 'p', fileName: 'pending.pdf', scanStatus: 'Pending' }),
                material({ id: 'i', fileName: 'bad.pdf', scanStatus: 'Infected' }),
                material({ id: 'c', title: 'Week 1', fileName: 'week1.pdf' }),
            ],
            usage,
        })

        const pending = (await screen.findByText('pending.pdf')).closest('li')!
        expect(within(pending).getByText('Scanning')).toBeInTheDocument()
        expect(within(pending).queryByRole('button', { name: /Download/ })).toBeNull()

        const infected = screen.getByText('bad.pdf').closest('li')!
        expect(within(infected).getByText(/a threat was found/)).toBeInTheDocument()
        expect(within(infected).queryByRole('button', { name: /Download/ })).toBeNull()

        const clean = screen.getByText('Week 1').closest('li')!
        expect(within(clean).getByText('week1.pdf')).toBeInTheDocument()
        expect(within(clean).getByRole('button', { name: 'Download: Week 1' })).toBeInTheDocument()
        expect(within(clean).getByRole('button', { name: 'Delete: Week 1' })).toBeInTheDocument()
    })

    it('adds an upload row per file and shows each file its own error', async () => {
        const upload = vi.spyOn(materialsApi, 'uploadMaterial').mockRejectedValue(
            new ApiError('x', 409, { error: 'QuotaExceeded', remainingBytes: 1024 }))
        renderTab({ materials: [], usage })
        await screen.findByText('No materials yet')

        fireEvent.change(screen.getByTestId('materials-file-input'), {
            target: { files: [new File(['%PDF'], 'notes.pdf'), new File(['MZ'], 'tool.exe')] },
        })

        expect(await screen.findByText('This file type isn\'t allowed.')).toBeInTheDocument()
        expect(await screen.findByText('Not enough space in this course: 1 KB left.')).toBeInTheDocument()
        expect(upload).toHaveBeenCalledTimes(1)
    })

    it('disables the drop zone on an archived course', async () => {
        renderTab({ materials: [material({})], usage }, 'Archived')

        const zone = await screen.findByRole('button', { name: /no files can be added/ })
        expect(zone).toHaveAttribute('aria-disabled', 'true')
        expect(screen.queryByRole('button', { name: /Delete/ })).toBeNull()
    })

    it('shows an error with Try again when the list fails', async () => {
        vi.spyOn(materialsApi, 'getMaterials').mockRejectedValue(new ApiError('x', 500))
        const client = new QueryClient({ defaultOptions: { queries: { retry: false } } })
        render(
            <QueryClientProvider client={client}>
                <ToastProvider>
                    <MaterialsTab courseId="c1" courseStatus="Published" />
                </ToastProvider>
            </QueryClientProvider>,
        )

        await waitFor(() => expect(screen.getByText('We couldn\'t load the materials.')).toBeInTheDocument())
        expect(screen.getByRole('button', { name: 'Try again' })).toBeInTheDocument()
    })
})
