import { fireEvent, screen, waitFor } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../../../../i18n'
import i18n from 'i18next'
import { materialsApi } from '../../../materials/api/materials-api'
import { material, recording, renderAt, stubApis } from './enrolled-test-utils'
import { QuickAccessCard } from './QuickAccessCard'

// 021 T024: data-model.md QuickAccess, FR-014.

describe('QuickAccessCard', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        await i18n.changeLanguage('en')
    })

    it('links to the newest Ready recording with its length, never a processing one', async () => {
        stubApis({
            recordings: [
                recording('old', 'Ready', '2026-12-01T10:00:00Z'),
                recording('new', 'Ready', '2026-12-05T10:00:00Z', 387),
                recording('busy', 'Processing', '2026-12-07T10:00:00Z'),
            ],
        })

        renderAt(<QuickAccessCard courseId="c1" />)

        const link = await screen.findByRole('link', { name: /Watch latest recording/ })
        expect(link).toHaveAttribute('href', '/recordings/new')
        expect(link).toHaveTextContent('6:27')
    })

    it('downloads the newest material, showing its type and size', async () => {
        stubApis({
            materials: [
                material('first', 'notes.pdf', '2026-11-01T10:00:00Z'),
                material('latest', 'Checklist.docx', '2026-12-07T10:00:00Z', 12 * 1024),
            ],
        })
        const link = vi.spyOn(materialsApi, 'getDownloadLink').mockReturnValue(new Promise(() => {}))

        renderAt(<QuickAccessCard courseId="c1" />)

        const button = await screen.findByRole('button', { name: /Download Checklist\.docx/ })
        expect(button).toHaveTextContent(/DOCX · 12\sKB/)

        fireEvent.click(button)
        await waitFor(() => expect(link).toHaveBeenCalledWith('c1', 'latest'))
        await waitFor(() => expect(button).toBeDisabled())
    })

    it('says when the download could not start', async () => {
        stubApis({ materials: [material('m', 'a.pdf', '2026-12-07T10:00:00Z')] })
        vi.spyOn(materialsApi, 'getDownloadLink').mockRejectedValue(new Error('boom'))

        renderAt(<QuickAccessCard courseId="c1" />)

        fireEvent.click(await screen.findByRole('button', { name: /Download a\.pdf/ }))
        expect(await screen.findByRole('alert')).toHaveTextContent("The download couldn't start.")
    })

    it('leaves out an entry whose part failed, and hides the card when both are empty', async () => {
        stubApis({ recordings: 'error', materials: [material('m', 'a.pdf', '2026-12-07T10:00:00Z')] })

        const { unmount } = renderAt(<QuickAccessCard courseId="c1" />)
        expect(await screen.findByRole('button', { name: /Download a\.pdf/ })).toBeInTheDocument()
        expect(screen.queryByRole('link', { name: /Watch latest recording/ })).not.toBeInTheDocument()
        unmount()

        stubApis({ recordings: [recording('busy', 'Processing', '2026-12-07T10:00:00Z')], materials: [] })
        const { container } = renderAt(<QuickAccessCard courseId="c1" />)
        await waitFor(() => expect(materialsApi.getMaterials).toHaveBeenCalled())
        expect(screen.queryByText('Quick access')).not.toBeInTheDocument()
        expect(container.querySelector('section')).toBeNull()
    })
})
