import { useEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import Hls from 'hls.js'

import { createLinkRefreshGuard, isExpiredLinkStatus } from '../replay'
import type { RecordingPlayback } from '../types'

const HLS_TYPE = 'application/vnd.apple.mpegurl'

interface RecordingPlayerProps {
    playback: RecordingPlayback
    /** Fetches a fresh playback link when the current one expires. */
    refreshPlayback: () => Promise<RecordingPlayback>
    onTimeUpdate: (seconds: number) => void
    label: string
    /** Where the video starts, in seconds (029). */
    startAt?: number
}

/**
 * The recording video (research R8): hls.js where Media Source Extensions exist, native HLS otherwise. An
 * expired link (401 or 403) is refreshed once and playback resumes where it was, playing again if it was
 * playing; a second failure in a row stops. No download controls, picture-in-picture or context menu.
 */
export function RecordingPlayer({ playback, refreshPlayback, onTimeUpdate, label, startAt = 0 }: RecordingPlayerProps) {
    const { t } = useTranslation()
    const videoRef = useRef<HTMLVideoElement>(null)
    const refreshRef = useRef(refreshPlayback)
    const [problem, setProblem] = useState<'stopped' | 'unsupported' | null>(null)
    const initialUrl = playback.playlistUrl

    useEffect(() => {
        refreshRef.current = refreshPlayback
    }, [refreshPlayback])

    useEffect(() => {
        const video = videoRef.current
        if (!video) return undefined

        const guard = createLinkRefreshGuard()
        let hls: Hls | null = null
        let disposed = false
        let refreshing = false

        const stop = () => {
            hls?.destroy()
            hls = null
            setProblem('stopped')
        }

        const recover = async () => {
            if (refreshing) return
            if (guard.onAuthFailure() === 'stop') {
                stop()
                return
            }

            refreshing = true
            // Read both before the new source resets the element: it would come back paused at 0.
            // Before the video has loaded, where it was to start.
            const position = video.readyState === 0 ? video.currentTime || startAt : video.currentTime
            const resume = !video.paused
            try {
                const next = await refreshRef.current()
                if (!disposed) load(next.playlistUrl, position, resume)
            } catch {
                if (!disposed) stop()
            } finally {
                refreshing = false
            }
        }

        const restore = (position: number, resume: boolean) => {
            if (position > 0) video.currentTime = position
            if (resume) {
                // A refused play() (autoplay policy) leaves the video paused where it was.
                void video.play()?.catch(() => {})
            }
        }

        const load = (url: string, position: number, resume: boolean) => {
            if (Hls.isSupported()) {
                hls?.destroy()
                const instance = new Hls()
                hls = instance
                instance.on(Hls.Events.ERROR, (_event, data) => {
                    if (isExpiredLinkStatus(data.response?.code)) {
                        void recover()
                    } else if (data.fatal) {
                        stop()
                    }
                })
                instance.on(Hls.Events.FRAG_LOADED, () => guard.onLoaded())
                instance.on(Hls.Events.MANIFEST_PARSED, () => restore(position, resume))
                instance.loadSource(url)
                instance.attachMedia(video)
                return
            }

            if (video.canPlayType(HLS_TYPE)) {
                video.src = url
                if (position > 0 || resume) {
                    video.addEventListener('loadedmetadata', () => restore(position, resume), { once: true })
                }
                return
            }

            setProblem('unsupported')
        }

        // Native HLS reports no status: any error is treated as an expired link once.
        const onNativeError = () => {
            if (!hls) void recover()
        }
        const onNativeLoaded = () => guard.onLoaded()
        video.addEventListener('error', onNativeError)
        video.addEventListener('canplay', onNativeLoaded)

        load(initialUrl, startAt, false)

        return () => {
            disposed = true
            video.removeEventListener('error', onNativeError)
            video.removeEventListener('canplay', onNativeLoaded)
            hls?.destroy()
        }
    }, [initialUrl, startAt])

    if (problem) {
        return (
            <div role="alert" className="flex aspect-video items-center justify-center rounded-xl bg-slate-900 p-6 text-center text-sm text-white">
                {problem === 'stopped' ? t('recordings.player.stopped') : t('recordings.player.unsupported')}
            </div>
        )
    }

    return (
        <video
            ref={videoRef}
            aria-label={label}
            controls
            playsInline
            controlsList="nodownload noremoteplayback"
            disablePictureInPicture
            onContextMenu={event => event.preventDefault()}
            onTimeUpdate={event => onTimeUpdate(event.currentTarget.currentTime)}
            onSeeked={event => onTimeUpdate(event.currentTarget.currentTime)}
            className="aspect-video w-full rounded-xl bg-black"
        />
    )
}
