import { act, render, screen, waitFor } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../../../i18n'
import i18n from 'i18next'
import type { RecordingPlayback } from '../types'
import { RecordingPlayer } from './RecordingPlayer'

// 013 research R8: an expired link is refreshed once; a second failure in a row stops playback.

type Handler = (event: string, data: Record<string, unknown>) => void

const { FakeHls, instances } = vi.hoisted(() => {
    const created: FakeHlsInstance[] = []

    class FakeHlsInstance {
        static isSupported = () => true

        static Events = { ERROR: 'hlsError', FRAG_LOADED: 'hlsFragLoaded', MANIFEST_PARSED: 'hlsManifestParsed' }

        handlers = new Map<string, Handler>()
        source: string | null = null
        destroyed = false

        constructor() {
            created.push(this)
        }

        on(event: string, handler: Handler) {
            this.handlers.set(event, handler)
        }

        loadSource(url: string) {
            this.source = url
        }

        attachMedia() {}

        destroy() {
            this.destroyed = true
        }

        emit(event: string, data: Record<string, unknown> = {}) {
            this.handlers.get(event)?.(event, data)
        }
    }

    return { FakeHls: FakeHlsInstance, instances: created }
})

vi.mock('hls.js', () => ({ default: FakeHls }))

const first: RecordingPlayback = { playlistUrl: 'http://api.test/p.m3u8?token=1', expiresAt: '', startedAt: '' }
const second: RecordingPlayback = { playlistUrl: 'http://api.test/p.m3u8?token=2', expiresAt: '', startedAt: '' }

function renderPlayer(refresh: () => Promise<RecordingPlayback>, startAt?: number) {
    return render(
        <RecordingPlayer playback={first} refreshPlayback={refresh} onTimeUpdate={() => {}} label="Recording" startAt={startAt} />,
    )
}

describe('RecordingPlayer', () => {
    beforeEach(async () => {
        instances.length = 0
        await i18n.changeLanguage('en')
    })

    it('has no download controls', () => {
        renderPlayer(vi.fn())

        const video = screen.getByLabelText('Recording')
        expect(video).toHaveAttribute('controlsList', 'nodownload noremoteplayback')
        expect(video).toHaveAttribute('disablePictureInPicture')
        expect(instances[0]?.source).toBe(first.playlistUrl)
    })

    it('refreshes an expired link once and loads the new playlist', async () => {
        const refresh = vi.fn().mockResolvedValue(second)
        renderPlayer(refresh)

        await act(async () => instances[0]!.emit(FakeHls.Events.ERROR, { response: { code: 403 }, fatal: false }))

        await waitFor(() => expect(instances[1]?.source).toBe(second.playlistUrl))
        expect(refresh).toHaveBeenCalledTimes(1)
        expect(instances[0]!.destroyed).toBe(true)
    })

    it('resumes playing at the same position after a refresh', async () => {
        const refresh = vi.fn().mockResolvedValue(second)
        const { container } = renderPlayer(refresh)
        const video = container.querySelector('video')!
        const play = vi.spyOn(video, 'play').mockResolvedValue(undefined)
        Object.defineProperty(video, 'paused', { configurable: true, get: () => false })
        video.currentTime = 42

        await act(async () => instances[0]!.emit(FakeHls.Events.ERROR, { response: { code: 403 } }))
        await waitFor(() => expect(instances).toHaveLength(2))
        act(() => instances[1]!.emit(FakeHls.Events.MANIFEST_PARSED))

        expect(video.currentTime).toBe(42)
        expect(play).toHaveBeenCalledTimes(1)
    })

    it('stays paused after a refresh if it was paused', async () => {
        const refresh = vi.fn().mockResolvedValue(second)
        const { container } = renderPlayer(refresh)
        const video = container.querySelector('video')!
        const play = vi.spyOn(video, 'play').mockResolvedValue(undefined)

        await act(async () => instances[0]!.emit(FakeHls.Events.ERROR, { response: { code: 403 } }))
        await waitFor(() => expect(instances).toHaveLength(2))
        act(() => instances[1]!.emit(FakeHls.Events.MANIFEST_PARSED))

        expect(play).not.toHaveBeenCalled()
    })

    it('starts at the given time without playing (029)', () => {
        const { container } = renderPlayer(vi.fn(), 90)
        const video = container.querySelector('video')!
        const play = vi.spyOn(video, 'play').mockResolvedValue(undefined)

        act(() => instances[0]!.emit(FakeHls.Events.MANIFEST_PARSED))

        expect(video.currentTime).toBe(90)
        expect(play).not.toHaveBeenCalled()
    })

    it('starts at the given time also when the first link had expired (029)', async () => {
        const { container } = renderPlayer(vi.fn().mockResolvedValue(second), 90)

        await act(async () => instances[0]!.emit(FakeHls.Events.ERROR, { response: { code: 403 } }))
        await waitFor(() => expect(instances).toHaveLength(2))
        act(() => instances[1]!.emit(FakeHls.Events.MANIFEST_PARSED))

        expect(container.querySelector('video')!.currentTime).toBe(90)
    })

    it('stops after a second failure in a row', async () => {
        const refresh = vi.fn().mockResolvedValue(second)
        renderPlayer(refresh)

        await act(async () => instances[0]!.emit(FakeHls.Events.ERROR, { response: { code: 401 } }))
        await waitFor(() => expect(instances[1]).toBeDefined())
        await act(async () => instances[1]!.emit(FakeHls.Events.ERROR, { response: { code: 401 } }))

        expect(await screen.findByText('Playback stopped. Reload the page to continue.')).toBeInTheDocument()
        expect(refresh).toHaveBeenCalledTimes(1)
    })

    it('refreshes again later once a segment loaded with the new link', async () => {
        const refresh = vi.fn().mockResolvedValue(second)
        renderPlayer(refresh)

        await act(async () => instances[0]!.emit(FakeHls.Events.ERROR, { response: { code: 401 } }))
        await waitFor(() => expect(instances[1]).toBeDefined())
        act(() => instances[1]!.emit(FakeHls.Events.FRAG_LOADED))
        await act(async () => instances[1]!.emit(FakeHls.Events.ERROR, { response: { code: 403 } }))

        await waitFor(() => expect(refresh).toHaveBeenCalledTimes(2))
    })
})
