import { useEffect, useRef } from 'react'
import { useTranslation } from 'react-i18next'
import { MonitorUp } from 'lucide-react'

import type { StageAudio, StageTile } from '../hooks/use-watch-classroom'

interface ObserverStageProps {
    tiles: StageTile[]
    audio: StageAudio[]
}

function VideoTile({ tile }: { tile: StageTile }) {
    const { t } = useTranslation()
    const videoRef = useRef<HTMLVideoElement>(null)

    useEffect(() => {
        const element = videoRef.current

        if (!element) return undefined

        tile.track.attach(element)
        return () => {
            tile.track.detach(element)
        }
    }, [tile.track])

    return (
        <figure className="relative aspect-video overflow-hidden rounded-lg bg-slate-900">
            <video
                ref={videoRef}
                muted
                autoPlay
                playsInline
                className={`size-full ${tile.isScreenShare ? 'object-contain' : 'object-cover'}`}
            />
            <figcaption className="absolute bottom-2 left-2 flex items-center gap-1 rounded bg-black/60 px-2 py-0.5 text-xs text-white">
                {tile.isScreenShare && <MonitorUp aria-hidden="true" className="size-3" />}
                {tile.isScreenShare ? t('liveClasses.watch.screenOf', { name: tile.name }) : tile.name}
            </figcaption>
        </figure>
    )
}

function AudioTrack({ audio }: { audio: StageAudio }) {
    const audioRef = useRef<HTMLAudioElement>(null)

    useEffect(() => {
        const element = audioRef.current

        if (!element) return undefined

        audio.track.attach(element)
        return () => {
            audio.track.detach(element)
        }
    }, [audio.track])

    return <audio ref={audioRef} autoPlay />
}

/**
 * Every participant's camera and screen share, with their audio (016 contracts/admin-ui.md "View-only
 * screen"). The Admin publishes nothing, so there are no media controls here.
 */
export function ObserverStage({ tiles, audio }: ObserverStageProps) {
    const { t } = useTranslation()
    const columns = tiles.length <= 1 ? 'grid-cols-1' : tiles.length <= 4 ? 'sm:grid-cols-2' : 'sm:grid-cols-2 xl:grid-cols-3'

    return (
        <section aria-label={t('liveClasses.watch.stage')} className="min-h-64 rounded-xl border border-slate-200 bg-slate-950 p-3">
            <div className="hidden">
                {audio.map(item => <AudioTrack key={item.key} audio={item} />)}
            </div>

            {tiles.length === 0 ? (
                <p className="flex h-64 items-center justify-center text-sm text-slate-300">
                    {t('liveClasses.watch.noVideo')}
                </p>
            ) : (
                <div className={`grid gap-3 ${columns}`}>
                    {tiles.map(tile => <VideoTile key={tile.key} tile={tile} />)}
                </div>
            )}
        </section>
    )
}
