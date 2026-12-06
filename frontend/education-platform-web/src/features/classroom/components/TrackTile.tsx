import { useEffect, useRef } from 'react'
import { useTranslation } from 'react-i18next'
import { MicOff, MonitorUp } from 'lucide-react'

import { Avatar } from '../../../components/ui/Avatar'
import type { StageTile } from '../hooks/use-livekit-room'

/** One camera, avatar or screen share with its name label and muted marker (017 contracts/classroom-ui.md). */
export function TrackTile({ tile }: { tile: StageTile }) {
    const { t } = useTranslation()
    const videoRef = useRef<HTMLVideoElement>(null)
    const { track } = tile

    useEffect(() => {
        const element = videoRef.current

        if (!element || !track) return undefined

        track.attach(element)
        return () => {
            track.detach(element)
        }
    }, [track])

    const label = tile.isScreenShare
        ? t('classroom.stage.screenOf', { name: tile.name })
        : tile.isLocal ? t('classroom.stage.you', { name: tile.name }) : tile.name

    return (
        <figure
            className={`relative aspect-video overflow-hidden rounded-lg bg-slate-800 ${tile.isSpeaking && !tile.isScreenShare ? 'ring-2 ring-emerald-400' : ''}`}
        >
            {track ? (
                <video
                    ref={videoRef}
                    muted
                    autoPlay
                    playsInline
                    className={`size-full ${tile.isScreenShare ? 'object-contain' : 'object-cover'} ${tile.isLocal && !tile.isScreenShare ? '-scale-x-100' : ''}`}
                />
            ) : (
                <div className="flex size-full items-center justify-center">
                    <Avatar name={tile.name} size="lg" decorative />
                </div>
            )}
            <figcaption className="absolute bottom-2 left-2 flex max-w-[90%] items-center gap-1 rounded bg-black/60 px-2 py-0.5 text-xs text-white">
                {tile.isScreenShare && <MonitorUp aria-hidden="true" className="size-3 shrink-0" />}
                <span className="truncate">{label}</span>
                {!tile.isScreenShare && tile.microphoneMuted && (
                    <MicOff aria-label={t('classroom.stage.muted')} role="img" className="size-3 shrink-0 text-red-300" />
                )}
            </figcaption>
        </figure>
    )
}
