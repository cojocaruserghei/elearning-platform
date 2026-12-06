import { useEffect, useRef, useState, type CSSProperties } from 'react'
import {
    ParticipantKind,
    Room,
    RoomEvent,
    Track,
    type Participant,
    type RemoteTrack,
} from 'livekit-client'

import { computeLayout, playAudioTrack, type LayoutParticipant, type LayoutTile } from './layout'

// Spec 013 contracts/recordings-ui.md "Layout page": the page egress records. It joins with egress's
// token, publishes nothing, plays every audio track and draws the layout. No router, auth or i18n.

const FRAME: CSSProperties = {
    position: 'fixed',
    inset: 0,
    width: 1280,
    height: 720,
    background: '#000',
    color: '#fff',
    fontFamily: 'system-ui, sans-serif',
    overflow: 'hidden',
}

function isRecorder(room: Room, participant: Participant): boolean {
    return participant === room.localParticipant || participant.kind === ParticipantKind.EGRESS
}

function hasVideo(participant: Participant, source: Track.Source): boolean {
    const publication = participant.getTrackPublication(source)
    return Boolean(publication?.track && !publication.isMuted)
}

function snapshot(room: Room): LayoutParticipant[] {
    return [...room.remoteParticipants.values()].map((participant) => ({
        identity: participant.identity,
        name: participant.name || participant.identity,
        role: participant.attributes.role,
        isRecorder: isRecorder(room, participant),
        hasCamera: hasVideo(participant, Track.Source.Camera),
        hasScreenShare: hasVideo(participant, Track.Source.ScreenShare),
    }))
}

function VideoTile({
    room,
    tile,
    style,
    showName,
}: {
    room: Room
    tile: LayoutTile
    style: CSSProperties
    showName: boolean
}) {
    const videoRef = useRef<HTMLVideoElement>(null)
    const participant = room.remoteParticipants.get(tile.identity)
    const source = tile.source === 'screen' ? Track.Source.ScreenShare : Track.Source.Camera
    const track = tile.source === 'placeholder' ? undefined : participant?.getTrackPublication(source)?.track

    useEffect(() => {
        const element = videoRef.current
        if (!track || !element) return undefined
        track.attach(element)
        return () => {
            track.detach(element)
        }
    }, [track])

    return (
        <div style={{ position: 'relative', background: '#1f2937', overflow: 'hidden', ...style }}>
            {track ? (
                <video
                    ref={videoRef}
                    muted
                    autoPlay
                    playsInline
                    style={{ width: '100%', height: '100%', objectFit: tile.source === 'screen' ? 'contain' : 'cover' }}
                />
            ) : (
                <div style={{ display: 'flex', height: '100%', alignItems: 'center', justifyContent: 'center', fontSize: 32 }}>
                    {tile.name}
                </div>
            )}
            {showName ? (
                <span
                    style={{
                        position: 'absolute',
                        left: 8,
                        bottom: 8,
                        padding: '2px 8px',
                        borderRadius: 4,
                        background: 'rgba(0, 0, 0, 0.6)',
                        fontSize: 16,
                    }}
                >
                    {tile.name}
                </span>
            ) : null}
        </div>
    )
}

export function RecordingLayout({ url, token }: { url: string; token: string }) {
    const [room] = useState(() => new Room({ adaptiveStream: false, dynacast: false }))
    const [participants, setParticipants] = useState<LayoutParticipant[]>([])
    const [connected, setConnected] = useState(false)
    const audioRef = useRef<HTMLDivElement>(null)
    const announced = useRef(false)

    useEffect(() => {
        const refresh = () => setParticipants(snapshot(room))
        const audioElements = new Map<string, HTMLMediaElement>()

        const onSubscribed = (track: RemoteTrack) => {
            if (track.kind === Track.Kind.Audio && audioRef.current && track.sid) {
                audioElements.set(track.sid, playAudioTrack(track, audioRef.current))
            }
            refresh()
        }
        const onUnsubscribed = (track: RemoteTrack) => {
            if (track.sid) {
                const element = audioElements.get(track.sid)
                if (element) {
                    track.detach(element)
                    element.remove()
                    audioElements.delete(track.sid)
                }
            }
            refresh()
        }

        room
            .on(RoomEvent.TrackSubscribed, onSubscribed)
            .on(RoomEvent.TrackUnsubscribed, onUnsubscribed)
            // TrackUnsubscribed fires while the publication still holds the track; TrackUnpublished fires
            // once it is gone. Without it a stopped screen share stays on screen until the next event.
            .on(RoomEvent.TrackUnpublished, refresh)
            .on(RoomEvent.TrackMuted, refresh)
            .on(RoomEvent.TrackUnmuted, refresh)
            .on(RoomEvent.ParticipantConnected, refresh)
            .on(RoomEvent.ParticipantDisconnected, refresh)
            .on(RoomEvent.ParticipantAttributesChanged, refresh)
            .on(RoomEvent.ParticipantNameChanged, refresh)

        let cancelled = false
        room
            .connect(url, token, { autoSubscribe: true })
            .then(() => {
                if (cancelled) return
                refresh()
                setConnected(true)
            })
            .catch((error: unknown) => {
                console.error('Recording layout could not connect', error)
            })

        return () => {
            cancelled = true
            room.removeAllListeners()
            void room.disconnect()
        }
    }, [room, url, token])

    // The egress template protocol: recording starts once the first layout is on screen.
    useEffect(() => {
        if (connected && !announced.current) {
            announced.current = true
            requestAnimationFrame(() => console.log('START_RECORDING'))
        }
    }, [connected])

    const layout = computeLayout(participants)

    return (
        <div style={FRAME}>
            <div ref={audioRef} style={{ display: 'none' }} />
            {layout.kind === 'fullscreen' ? (
                <VideoTile room={room} tile={layout.tile} showName={false} style={{ width: '100%', height: '100%' }} />
            ) : null}
            {layout.kind === 'grid' ? (
                <div
                    style={{
                        display: 'grid',
                        gridTemplateColumns: `repeat(${layout.columns}, 1fr)`,
                        gridAutoRows: '1fr',
                        gap: 4,
                        width: '100%',
                        height: '100%',
                        padding: 4,
                        boxSizing: 'border-box',
                    }}
                >
                    {layout.tiles.map((tile) => (
                        <VideoTile
                            key={tile.key}
                            room={room}
                            tile={tile}
                            showName
                            style={tile.large ? { gridColumn: 'span 2', gridRow: 'span 2' } : {}}
                        />
                    ))}
                </div>
            ) : null}
        </div>
    )
}
