import { useEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { ChevronLeft, ChevronRight } from 'lucide-react'

import type { StageAudio, StageTile } from '../hooks/use-livekit-room'
import { orderTiles, pageCount, stageTiles, tilesOnPage } from '../tile-order'
import { TrackTile } from './TrackTile'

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

interface VideoGridProps {
    tiles: StageTile[]
    audio: StageAudio[]
}

/**
 * The stage: screen share first, then the teacher, then the students the teacher allowed, nine tiles a
 * page (017 contracts/classroom-ui.md "In the room"). Students who are not allowed stay off the stage and
 * in the participants list. Only the tiles on the current page attach their video, so adaptive stream
 * pauses the rest (SC-004). Audio plays for everyone.
 */
export function VideoGrid({ tiles, audio }: VideoGridProps) {
    const { t } = useTranslation()
    const [page, setPage] = useState(0)
    const onStage = stageTiles(tiles)
    const hiddenCount = new Set(tiles.filter(tile => !onStage.includes(tile)).map(tile => tile.identity)).size
    const ordered = orderTiles(onStage)
    const pages = pageCount(ordered.length)
    const current = Math.min(page, pages - 1)
    const visible = tilesOnPage(ordered, current)
    const columns = visible.length <= 1 ? 'grid-cols-1' : visible.length <= 4 ? 'sm:grid-cols-2' : 'sm:grid-cols-2 xl:grid-cols-3'

    return (
        <section aria-label={t('classroom.stage.label')} className="min-h-64 rounded-xl bg-slate-950 p-3">
            <div className="hidden">
                {audio.map(item => <AudioTrack key={item.key} audio={item} />)}
            </div>

            <div className={`grid gap-3 ${columns}`}>
                {visible.map(tile => <TrackTile key={tile.key} tile={tile} />)}
            </div>

            {hiddenCount > 0 && (
                <p className="mt-3 text-center text-sm text-slate-300">
                    {t('classroom.stage.hiddenStudents', { count: hiddenCount })}
                </p>
            )}

            {pages > 1 && (
                <nav aria-label={t('classroom.stage.pages')} className="mt-3 flex items-center justify-center gap-3 text-sm text-slate-200">
                    <button
                        type="button"
                        onClick={() => setPage(Math.max(0, current - 1))}
                        disabled={current === 0}
                        aria-label={t('classroom.stage.previous')}
                        className="rounded-full p-1 hover:bg-white/10 disabled:opacity-40"
                    >
                        <ChevronLeft aria-hidden="true" className="size-5" />
                    </button>
                    <span aria-live="polite">{t('classroom.stage.page', { page: current + 1, total: pages })}</span>
                    <button
                        type="button"
                        onClick={() => setPage(Math.min(pages - 1, current + 1))}
                        disabled={current >= pages - 1}
                        aria-label={t('classroom.stage.next')}
                        className="rounded-full p-1 hover:bg-white/10 disabled:opacity-40"
                    >
                        <ChevronRight aria-hidden="true" className="size-5" />
                    </button>
                </nav>
            )}
        </section>
    )
}
