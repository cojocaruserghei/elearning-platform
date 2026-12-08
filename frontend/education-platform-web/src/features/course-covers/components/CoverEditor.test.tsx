import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { useEffect, useRef } from 'react'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../../../i18n'
import i18n from 'i18next'
import { ToastProvider } from '../../../components/ui/Toast'
import { ApiError } from '../../../lib/api-client'
import type { Course } from '../../courses/types'
import { courseCoversApi } from '../api/course-covers-api'
import { MAX_COVER_BYTES } from '../cover-rules'
import type { CoverUploadStatus } from '../types'
import { CoverEditor } from './CoverEditor'

// 019 US1 and contracts/ui.md "CoverEditor". jsdom can't run the cropper, so a stub reports a fixed area.
const croppedArea = { x: 100.4, y: 50.2, width: 1280.3, height: 720.1 }

vi.mock('react-easy-crop', () => ({
    default: function CropperStub(props: {
        onCropComplete: (percent: typeof croppedArea, pixels: typeof croppedArea) => void
    }) {
        // Report once, like the real cropper after the picture loads; the callback is new on every render.
        const report = useRef(props.onCropComplete)

        useEffect(() => {
            report.current({ x: 5, y: 5, width: 60, height: 60 }, croppedArea)
        }, [])

        return <div data-testid="cropper" />
    },
}))

function course(overrides: Partial<Course> = {}): Course {
    return {
        id: 'c1',
        title: 'Linear algebra',
        description: null,
        teacherId: 't1',
        status: 'Draft',
        createdAt: '2026-12-01T10:00:00Z',
        updatedAt: '2026-12-01T10:00:00Z',
        coverUrl: null,
        coverBannerUrl: null,
        coverUploadStatus: null,
        ...overrides,
    }
}

const bigEnough = () => Promise.resolve({ width: 1920, height: 1080 })

function renderEditor(value: Course, readSize = bigEnough) {
    const client = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })

    return render(
        <QueryClientProvider client={client}>
            <ToastProvider>
                <CoverEditor course={value} readSize={readSize} />
            </ToastProvider>
        </QueryClientProvider>,
    )
}

function file(name: string, size = 10, type = '') {
    const result = new File(['x'], name, { type })
    Object.defineProperty(result, 'size', { value: size })
    return result
}

function choose(value: File) {
    fireEvent.change(screen.getByLabelText('Choose an image'), { target: { files: [value] } })
}

describe('CoverEditor', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        HTMLDialogElement.prototype.close ??= function close(this: HTMLDialogElement) {
            this.removeAttribute('open')
        }
        URL.createObjectURL = vi.fn(() => 'blob:cover')
        URL.revokeObjectURL = vi.fn()
        await i18n.changeLanguage('en')
    })

    it('shows the placeholder and the rules without a cover', () => {
        renderEditor(course())

        expect(screen.getByRole('img', { name: 'No cover yet' })).toBeInTheDocument()
        expect(screen.getByText(/JPEG, PNG or WebP, up to 5 MB/)).toBeInTheDocument()
        expect(screen.queryByRole('button', { name: 'Remove cover' })).not.toBeInTheDocument()
    })

    it('refuses the wrong type without uploading', async () => {
        const upload = vi.spyOn(courseCoversApi, 'upload')
        renderEditor(course())

        choose(file('cover.gif', 10, 'image/gif'))

        expect(await screen.findByRole('alert')).toHaveTextContent('Use a JPEG, PNG or WebP image.')
        expect(upload).not.toHaveBeenCalled()
    })

    it('refuses a picture over 5 MB', async () => {
        renderEditor(course())

        choose(file('cover.jpg', MAX_COVER_BYTES + 1))

        expect(await screen.findByRole('alert')).toHaveTextContent('larger than 5 MB')
    })

    it('refuses a picture under 640 × 360', async () => {
        renderEditor(course(), () => Promise.resolve({ width: 600, height: 400 }))

        choose(file('small.png'))

        expect(await screen.findByRole('alert')).toHaveTextContent('too small')
        expect(screen.queryByTestId('cropper')).not.toBeInTheDocument()
    })

    it('frames, previews and uploads whole-pixel 16:9 crop values', async () => {
        const upload = vi.spyOn(courseCoversApi, 'upload').mockResolvedValue({ coverUploadStatus: 'Scanning' })
        renderEditor(course())

        choose(file('cover.jpg'))

        expect(await screen.findByRole('heading', { name: 'Frame the cover' })).toBeInTheDocument()
        expect(screen.getByLabelText('Zoom')).toHaveAttribute('max', String(1920 / 640))
        expect(screen.getByTestId('cover-card-preview')).toBeInTheDocument()

        fireEvent.click(screen.getByRole('button', { name: 'Save cover' }))

        await waitFor(() => expect(upload).toHaveBeenCalledTimes(1))
        const [courseId, sent, crop] = upload.mock.calls[0]!
        expect(courseId).toBe('c1')
        expect(sent.name).toBe('cover.jpg')
        expect(crop).toEqual({ x: 100, y: 50, width: 1280, height: 720 })
        await waitFor(() => expect(screen.queryByRole('heading', { name: 'Frame the cover' })).not.toBeInTheDocument())
    })

    it('shows a server check failure inside the frame dialog', async () => {
        vi.spyOn(courseCoversApi, 'upload').mockRejectedValue(new ApiError('bad', 400, { error: 'InvalidCrop' }))
        renderEditor(course())

        choose(file('cover.png'))
        fireEvent.click(await screen.findByRole('button', { name: 'Save cover' }))

        expect(await screen.findByText("The frame doesn't fit the image. Frame it again.")).toBeInTheDocument()
        expect(screen.getByRole('heading', { name: 'Frame the cover' })).toBeInTheDocument()
    })

    it.each<[CoverUploadStatus, string]>([
        ['Scanning', 'Checking the new cover'],
        ['Rejected', "The new cover couldn't be used"],
    ])('shows the %s state', (status, text) => {
        renderEditor(course({ coverUploadStatus: status }))

        expect(screen.getByText(new RegExp(text))).toBeInTheDocument()
    })

    it('hides Rejected after Dismiss', () => {
        renderEditor(course({ coverUploadStatus: 'Rejected' }))

        fireEvent.click(screen.getByRole('button', { name: 'Dismiss' }))

        expect(screen.queryByText(/couldn't be used/)).not.toBeInTheDocument()
    })

    it('offers Change and Remove with a cover, and removes after confirming', async () => {
        const remove = vi.spyOn(courseCoversApi, 'remove').mockResolvedValue(undefined)
        renderEditor(course({ coverUrl: 'https://storage.test/card.webp?sig=x' }))

        expect(screen.getByLabelText('Change image')).toBeInTheDocument()

        fireEvent.click(screen.getByRole('button', { name: 'Remove cover' }))
        expect(screen.getByRole('heading', { name: 'Remove the cover?' })).toBeInTheDocument()
        fireEvent.click(screen.getAllByRole('button', { name: 'Remove cover' }).at(-1)!)

        await waitFor(() => expect(remove).toHaveBeenCalledWith('c1'))
        expect(await screen.findByText('Cover removed.')).toBeInTheDocument()
    })
})
