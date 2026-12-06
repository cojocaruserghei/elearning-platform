import { useCallback, useEffect, useState } from 'react'
import {
    createLocalAudioTrack,
    createLocalVideoTrack,
    Room,
    type LocalAudioTrack,
    type LocalVideoTrack,
} from 'livekit-client'

import { deviceProblemOf, type DeviceProblem } from '../device-problems'

export interface DeviceChoice {
    cameraId: string | null
    microphoneId: string | null
    cameraOn: boolean
    microphoneOn: boolean
}

interface TrackSlot<T> {
    key: string
    track: T | null
    problem: DeviceProblem | null
}

const EMPTY_SLOT = { key: '', track: null, problem: null }

function slotKey(on: boolean, deviceId: string | null, attempt: number): string {
    return on ? `${deviceId ?? 'default'}#${attempt}` : ''
}

/** Microphone level 0–1 from an analyser on the local track, updated about ten times a second. */
function useMicrophoneLevel(track: LocalAudioTrack | null): number {
    const [level, setLevel] = useState(0)

    useEffect(() => {
        if (!track) {
            return undefined
        }

        const context = new AudioContext()
        const source = context.createMediaStreamSource(new MediaStream([track.mediaStreamTrack]))
        const analyser = context.createAnalyser()
        analyser.fftSize = 512
        source.connect(analyser)
        const samples = new Uint8Array(analyser.fftSize)

        const timer = window.setInterval(() => {
            analyser.getByteTimeDomainData(samples)
            let peak = 0

            for (const sample of samples) {
                peak = Math.max(peak, Math.abs(sample - 128) / 128)
            }

            setLevel(Math.min(1, peak * 1.5))
        }, 100)

        return () => {
            window.clearInterval(timer)
            source.disconnect()
            void context.close()
        }
    }, [track])

    return track ? level : 0
}

/**
 * The pre-join preview (017 research R2): lists cameras and microphones, opens the chosen ones as local
 * tracks, reports a microphone level, and turns device errors into "access refused", "device busy" or
 * "no device". The preview tracks stop when the choice changes or the screen leaves pre-join.
 */
export function useDevicePreview() {
    const [choice, setChoice] = useState<DeviceChoice>({ cameraId: null, microphoneId: null, cameraOn: true, microphoneOn: true })
    const [cameras, setCameras] = useState<MediaDeviceInfo[]>([])
    const [microphones, setMicrophones] = useState<MediaDeviceInfo[]>([])
    const [attempt, setAttempt] = useState(0)
    const [video, setVideo] = useState<TrackSlot<LocalVideoTrack>>(EMPTY_SLOT)
    const [audio, setAudio] = useState<TrackSlot<LocalAudioTrack>>(EMPTY_SLOT)

    const videoKey = slotKey(choice.cameraOn, choice.cameraId, attempt)
    const audioKey = slotKey(choice.microphoneOn, choice.microphoneId, attempt)

    const refreshDevices = useCallback(async () => {
        try {
            const [videoInputs, audioInputs] = await Promise.all([
                Room.getLocalDevices('videoinput', false),
                Room.getLocalDevices('audioinput', false),
            ])

            setCameras(videoInputs.filter(device => device.deviceId !== ''))
            setMicrophones(audioInputs.filter(device => device.deviceId !== ''))
        } catch {
            // Listing devices is best effort; opening a track reports the real problem.
        }
    }, [])

    useEffect(() => {
        if (videoKey === '') {
            return undefined
        }

        let cancelled = false
        let opened: LocalVideoTrack | null = null

        createLocalVideoTrack(choice.cameraId ? { deviceId: choice.cameraId } : {})
            .then(track => {
                if (cancelled) {
                    track.stop()
                    return
                }

                opened = track
                setVideo({ key: videoKey, track, problem: null })
                void refreshDevices()
            })
            .catch((error: unknown) => {
                if (!cancelled) setVideo({ key: videoKey, track: null, problem: deviceProblemOf(error) ?? 'busy' })
            })

        return () => {
            cancelled = true
            opened?.stop()
        }
    }, [videoKey, choice.cameraId, refreshDevices])

    useEffect(() => {
        if (audioKey === '') {
            return undefined
        }

        let cancelled = false
        let opened: LocalAudioTrack | null = null

        createLocalAudioTrack(choice.microphoneId ? { deviceId: choice.microphoneId } : {})
            .then(track => {
                if (cancelled) {
                    track.stop()
                    return
                }

                opened = track
                setAudio({ key: audioKey, track, problem: null })
                void refreshDevices()
            })
            .catch((error: unknown) => {
                if (!cancelled) setAudio({ key: audioKey, track: null, problem: deviceProblemOf(error) ?? 'busy' })
            })

        return () => {
            cancelled = true
            opened?.stop()
        }
    }, [audioKey, choice.microphoneId, refreshDevices])

    // A slot left over from an older choice is not shown.
    const videoTrack = video.key === videoKey ? video.track : null
    const audioTrack = audio.key === audioKey ? audio.track : null
    const cameraProblem = video.key === videoKey ? video.problem : null
    const microphoneProblem = audio.key === audioKey ? audio.problem : null
    const level = useMicrophoneLevel(audioTrack)

    const update = useCallback((next: Partial<DeviceChoice>) => setChoice(current => ({ ...current, ...next })), [])
    const retry = useCallback(() => setAttempt(current => current + 1), [])

    return {
        choice,
        update,
        retry,
        cameras,
        microphones,
        videoTrack,
        level,
        cameraProblem,
        microphoneProblem,
        isOpeningCamera: choice.cameraOn && video.key !== videoKey,
    }
}
