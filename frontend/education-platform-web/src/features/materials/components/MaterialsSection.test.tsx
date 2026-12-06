import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../../../i18n'
import i18n from 'i18next'
import { ToastProvider } from '../../../components/ui/Toast'
import { materialsApi } from '../api/materials-api'
import type { Material, MaterialsResponse } from '../types'
import { MaterialsSection } from './MaterialsSection'

// 012 US2 and contracts/course-content-ui.md, the student's Materials section.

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

function renderSection(response: MaterialsResponse) {
    vi.spyOn(materialsApi, 'getMaterials').mockResolvedValue(response)
    const client = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })

    return render(
        <QueryClientProvider client={client}>
            <ToastProvider>
                <MaterialsSection courseId="c1" />
            </ToastProvider>
        </QueryClientProvider>,
    )
}

describe('MaterialsSection', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        await i18n.changeLanguage('en')
    })

    it('shows the empty state', async () => {
        renderSection({ materials: [], usage: null })

        expect(await screen.findByText('No materials yet')).toBeInTheDocument()
        expect(screen.queryByRole('progressbar')).toBeNull()
        expect(screen.queryByRole('button', { name: /Drop files here/ })).toBeNull()
    })

    it('lists materials read-only: Download, no Delete, no status, no usage', async () => {
        renderSection({
            materials: [material({ id: 'a', title: 'Week 1' }), material({ id: 'b', fileName: 'notes.docx' })],
            usage: null,
        })

        const row = (await screen.findByText('Week 1')).closest('li')!
        expect(within(row).getByRole('button', { name: 'Download: Week 1' })).toBeInTheDocument()
        expect(screen.getByRole('button', { name: 'Download: notes.docx' })).toBeInTheDocument()
        expect(screen.queryByRole('button', { name: /Delete/ })).toBeNull()
        expect(screen.queryByText('Scanning')).toBeNull()
        expect(screen.queryByRole('progressbar')).toBeNull()
    })

    it('asks for a signed link and follows it', async () => {
        const getLink = vi.spyOn(materialsApi, 'getDownloadLink').mockResolvedValue({
            url: 'https://files.test/week1.pdf?sig=1',
            expiresAt: '2026-12-06T10:05:00Z',
        })
        const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => {})
        renderSection({ materials: [material({ id: 'm7', title: 'Week 1' })], usage: null })

        fireEvent.click(await screen.findByRole('button', { name: 'Download: Week 1' }))

        await waitFor(() => expect(click).toHaveBeenCalledOnce())
        expect(getLink).toHaveBeenCalledWith('c1', 'm7')
        expect((click.mock.contexts[0] as HTMLAnchorElement).href).toBe('https://files.test/week1.pdf?sig=1')
    })

    it('shows an error with Retry when the link cannot be made', async () => {
        const getLink = vi.spyOn(materialsApi, 'getDownloadLink').mockRejectedValue(new Error('offline'))
        renderSection({ materials: [material({ title: 'Week 1' })], usage: null })

        fireEvent.click(await screen.findByRole('button', { name: 'Download: Week 1' }))

        expect(await screen.findByRole('alert')).toHaveTextContent("The download couldn't start.")
        const retry = screen.getByRole('button', { name: 'Try again' })
        fireEvent.click(retry)
        await waitFor(() => expect(getLink).toHaveBeenCalledTimes(2))
    })
})
