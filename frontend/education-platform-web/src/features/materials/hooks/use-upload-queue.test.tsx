import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { act, renderHook, waitFor } from '@testing-library/react'
import type { ReactNode } from 'react'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import { ApiError, type UploadOptions } from '../../../lib/api-client'
import { materialsApi } from '../api/materials-api'
import type { Material } from '../types'
import { useUploadQueue } from './use-upload-queue'

interface Call {
    file: File
    options: UploadOptions
    resolve: (material: Material) => void
    reject: (error: unknown) => void
}

let calls: Call[] = []

function file(name: string, size = 10): File {
    return new File([new Uint8Array(size)], name)
}

function setup() {
    const client = new QueryClient({ defaultOptions: { queries: { retry: false } } })
    const invalidate = vi.spyOn(client, 'invalidateQueries')
    const wrapper = ({ children }: { children: ReactNode }) => (
        <QueryClientProvider client={client}>{children}</QueryClientProvider>
    )

    return { ...renderHook(() => useUploadQueue('c1'), { wrapper }), invalidate }
}

describe('useUploadQueue', () => {
    beforeEach(() => {
        calls = []
        vi.spyOn(materialsApi, 'uploadMaterial').mockImplementation((_courseId, uploaded, _details, options) =>
            new Promise((resolve, reject) => {
                calls.push({ file: uploaded, options: options ?? {}, resolve, reject })
                options?.signal?.addEventListener('abort', () => reject(new DOMException('cancelled', 'AbortError')))
            }))
    })

    it('uploads two at a time and starts the next when one finishes', async () => {
        const { result } = setup()

        act(() => result.current.addFiles([file('a.pdf'), file('b.pdf'), file('c.pdf')]))

        expect(calls.map(call => call.file.name)).toEqual(['a.pdf', 'b.pdf'])
        expect(result.current.items.map(item => item.status)).toEqual(['uploading', 'uploading', 'waiting'])

        await act(async () => calls[0]!.resolve({ id: 'm1' } as Material))

        await waitFor(() => expect(calls).toHaveLength(3))
        expect(result.current.items.map(item => item.name)).toEqual(['b.pdf', 'c.pdf'])
    })

    it('shows a failing client check at once and never sends the file', () => {
        const { result } = setup()

        act(() => result.current.addFiles([file('virus.exe'), file('big.pdf', 25 * 1024 * 1024 + 1)]))

        expect(calls).toHaveLength(0)
        expect(result.current.items.map(item => item.error?.key)).toEqual(['type', 'tooLarge'])
    })

    it('tracks progress per file', () => {
        const { result } = setup()

        act(() => result.current.addFiles([file('a.pdf')]))
        act(() => calls[0]!.options.onProgress?.(30, 120))

        expect(result.current.items[0]!.progress).toBe(0.25)
    })

    it('shows the server error on its row, with the remaining space for the quota', async () => {
        const { result, invalidate } = setup()

        act(() => result.current.addFiles([file('a.pdf')]))
        await act(async () => calls[0]!.reject(new ApiError('x', 409, { error: 'QuotaExceeded', remainingBytes: 512 })))

        expect(result.current.items[0]).toMatchObject({ status: 'error', error: { key: 'quota', remainingBytes: 512 } })
        expect(invalidate).toHaveBeenCalled()
    })

    it('removes a cancelled upload and starts the next one', async () => {
        const { result } = setup()

        act(() => result.current.addFiles([file('a.pdf'), file('b.pdf'), file('c.pdf')]))
        await act(async () => result.current.cancel(result.current.items[0]!.id))

        await waitFor(() => expect(calls).toHaveLength(3))
        expect(result.current.items.map(item => item.name)).toEqual(['b.pdf', 'c.pdf'])
    })

    it('cancels a waiting upload without sending it', async () => {
        const { result } = setup()

        act(() => result.current.addFiles([file('a.pdf'), file('b.pdf'), file('c.pdf')]))
        act(() => result.current.cancel(result.current.items[2]!.id))
        await act(async () => calls[0]!.resolve({ id: 'm1' } as Material))
        await act(async () => calls[1]!.resolve({ id: 'm2' } as Material))

        expect(calls).toHaveLength(2)
        await waitFor(() => expect(result.current.items).toHaveLength(0))
    })

    it('leaving the tab aborts what runs and never starts what was waiting', async () => {
        const { result, unmount } = setup()

        act(() => result.current.addFiles([file('a.pdf'), file('b.pdf'), file('c.pdf'), file('d.pdf')]))
        unmount()
        await act(async () => {})

        expect(calls.map(call => call.options.signal?.aborted)).toEqual([true, true])
        expect(calls).toHaveLength(2)
    })
})
