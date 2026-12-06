import { useEffect, useRef } from 'react'
import { useTranslation } from 'react-i18next'
import { Mic, MicOff, Video, VideoOff } from 'lucide-react'
import type { LocalVideoTrack } from 'livekit-client'

import type { DeviceProblem } from '../device-problems'
import { useDevicePreview, type DeviceChoice } from '../hooks/use-device-preview'

const PROBLEM_KEYS: Record<DeviceProblem, string> = {
    denied: 'classroom.prejoin.denied',
    busy: 'classroom.prejoin.busy',
    missing: 'classroom.prejoin.missing',
}

function Preview({ track }: { track: LocalVideoTrack | null }) {
    const videoRef = useRef<HTMLVideoElement>(null)

    useEffect(() => {
        const element = videoRef.current

        if (!element || !track) return undefined

        track.attach(element)
        return () => {
            track.detach(element)
        }
    }, [track])

    return track
        ? <video ref={videoRef} muted autoPlay playsInline className="size-full -scale-x-100 object-cover" />
        : null
}

interface PreJoinProps {
    /** False for students the teacher has not allowed yet: they enter to watch and listen. */
    canPublish: boolean
    isEntering: boolean
    onEnter: (choice: DeviceChoice) => void
}

/**
 * Pre-join (017 contracts/classroom-ui.md): camera preview, microphone meter, device pickers and toggles.
 * Entering never depends on a device: a refused, busy or missing device only shows a message (FR-003).
 */
export function PreJoin({ canPublish, isEntering, onEnter }: PreJoinProps) {
    const { t } = useTranslation()
    const preview = useDevicePreview()
    const { choice, update } = preview
    const problems = [preview.cameraProblem, preview.microphoneProblem].filter((problem): problem is DeviceProblem => problem !== null)
    const select = 'w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm disabled:bg-slate-100'
    const toggle = 'inline-flex size-11 items-center justify-center rounded-full focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-500'

    return (
        <section aria-labelledby="prejoin-title" className="mx-auto grid max-w-4xl gap-6 rounded-xl border border-slate-200 bg-white p-5 md:grid-cols-[3fr_2fr]">
            <div className="space-y-3">
                <div className="relative flex aspect-video items-center justify-center overflow-hidden rounded-lg bg-slate-900 text-sm text-slate-300">
                    {preview.videoTrack
                        ? <Preview track={preview.videoTrack} />
                        : <span>{choice.cameraOn ? (preview.isOpeningCamera ? t('classroom.prejoin.opening') : t('classroom.prejoin.noPreview')) : t('classroom.prejoin.cameraIsOff')}</span>}
                </div>

                <div className="flex items-center justify-center gap-3">
                    <button
                        type="button"
                        aria-pressed={choice.cameraOn}
                        aria-label={choice.cameraOn ? t('classroom.controls.cameraOff') : t('classroom.controls.cameraOn')}
                        title={choice.cameraOn ? t('classroom.controls.cameraOff') : t('classroom.controls.cameraOn')}
                        onClick={() => update({ cameraOn: !choice.cameraOn })}
                        className={`${toggle} ${choice.cameraOn ? 'bg-slate-100 text-slate-900' : 'bg-red-600 text-white'}`}
                    >
                        {choice.cameraOn ? <Video aria-hidden="true" className="size-5" /> : <VideoOff aria-hidden="true" className="size-5" />}
                    </button>
                    <button
                        type="button"
                        aria-pressed={choice.microphoneOn}
                        aria-label={choice.microphoneOn ? t('classroom.controls.microphoneOff') : t('classroom.controls.microphoneOn')}
                        title={choice.microphoneOn ? t('classroom.controls.microphoneOff') : t('classroom.controls.microphoneOn')}
                        onClick={() => update({ microphoneOn: !choice.microphoneOn })}
                        className={`${toggle} ${choice.microphoneOn ? 'bg-slate-100 text-slate-900' : 'bg-red-600 text-white'}`}
                    >
                        {choice.microphoneOn ? <Mic aria-hidden="true" className="size-5" /> : <MicOff aria-hidden="true" className="size-5" />}
                    </button>
                </div>
            </div>

            <div className="flex flex-col gap-4">
                <h2 id="prejoin-title" className="text-lg font-semibold text-slate-900">{t('classroom.prejoin.title')}</h2>

                <label className="space-y-1 text-sm font-medium text-slate-700">
                    <span>{t('classroom.prejoin.camera')}</span>
                    <select
                        className={select}
                        value={choice.cameraId ?? ''}
                        disabled={preview.cameras.length === 0}
                        onChange={event => update({ cameraId: event.target.value || null })}
                    >
                        <option value="">{t('classroom.prejoin.defaultDevice')}</option>
                        {preview.cameras.map(device => (
                            <option key={device.deviceId} value={device.deviceId}>{device.label || device.deviceId}</option>
                        ))}
                    </select>
                </label>

                <label className="space-y-1 text-sm font-medium text-slate-700">
                    <span>{t('classroom.prejoin.microphone')}</span>
                    <select
                        className={select}
                        value={choice.microphoneId ?? ''}
                        disabled={preview.microphones.length === 0}
                        onChange={event => update({ microphoneId: event.target.value || null })}
                    >
                        <option value="">{t('classroom.prejoin.defaultDevice')}</option>
                        {preview.microphones.map(device => (
                            <option key={device.deviceId} value={device.deviceId}>{device.label || device.deviceId}</option>
                        ))}
                    </select>
                </label>

                <div className="space-y-1">
                    <span id="prejoin-level" className="text-sm font-medium text-slate-700">{t('classroom.prejoin.level')}</span>
                    <div
                        role="meter"
                        aria-labelledby="prejoin-level"
                        aria-valuemin={0}
                        aria-valuemax={100}
                        aria-valuenow={Math.round(preview.level * 100)}
                        className="h-2 overflow-hidden rounded-full bg-slate-200"
                    >
                        <div className="h-full bg-emerald-500 transition-[width]" style={{ width: `${Math.round(preview.level * 100)}%` }} />
                    </div>
                </div>

                {problems.length > 0 && (
                    <div role="alert" className="space-y-2 rounded-lg bg-amber-50 p-3 text-sm text-amber-900">
                        {[...new Set(problems)].map(problem => <p key={problem}>{t(PROBLEM_KEYS[problem])}</p>)}
                        <button type="button" onClick={preview.retry} className="font-medium underline">
                            {t('common.retry')}
                        </button>
                    </div>
                )}

                {!canPublish && <p className="text-sm text-slate-600">{t('classroom.prejoin.studentHint')}</p>}

                <button
                    type="button"
                    disabled={isEntering}
                    onClick={() => onEnter(choice)}
                    className="mt-auto rounded-lg bg-blue-600 px-4 py-2.5 text-sm font-semibold text-white hover:bg-blue-700 disabled:opacity-60"
                >
                    {isEntering ? t('classroom.states.connecting') : t('classroom.prejoin.enter')}
                </button>
            </div>
        </section>
    )
}
