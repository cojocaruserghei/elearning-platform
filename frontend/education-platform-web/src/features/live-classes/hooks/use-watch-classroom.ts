import { useCallback, useEffect, useRef, useState } from 'react'
import {
    DisconnectReason,
    Room,
    RoomEvent,
    Track,
    type RemoteAudioTrack,
    type RemoteVideoTrack,
} from 'livekit-client'

import { ApiError } from '../../../lib/api-client'
import { liveClassesApi } from '../api/live-classes-api'
import type { WatchClassroomResponse } from '../types'

export type WatchStatus = 'connecting' | 'connected' | 'ended' | 'lost' | 'forbidden' | 'notFound'

export interface StageTile {
    key: string
    name: string
    isScreenShare: boolean
    track: RemoteVideoTrack
}

export interface StageAudio {
    key: string
    track: RemoteAudioTrack
}

interface StageSnapshot {
    tiles: StageTile[]
    audio: StageAudio[]
}

const EMPTY_STAGE: StageSnapshot = { tiles: [], audio: [] }

function snapshot(room: Room): StageSnapshot {
    const tiles: StageTile[] = []
    const audio: StageAudio[] = []

    for (const participant of room.remoteParticipants.values()) {
        const name = participant.name || participant.identity

        for (const publication of participant.trackPublications.values()) {
            const track = publication.track

            if (!track || publication.isMuted) {
                continue
            }

            if (track.kind === Track.Kind.Video
                && (publication.source === Track.Source.Camera || publication.source === Track.Source.ScreenShare)) {
                tiles.push({
                    key: `${participant.identity}:${publication.trackSid}`,
                    name,
                    isScreenShare: publication.source === Track.Source.ScreenShare,
                    track: track as RemoteVideoTrack,
                })
            } else if (track.kind === Track.Kind.Audio) {
                audio.push({ key: `${participant.identity}:${publication.trackSid}`, track: track as RemoteAudioTrack })
            }
        }
    }

    // Screen shares first: they are what the class is looking at.
    tiles.sort((a, b) => Number(b.isScreenShare) - Number(a.isScreenShare))

    return { tiles, audio }
}

function statusForWatchError(error: unknown): WatchStatus {
    if (error instanceof ApiError) {
        if (error.status === 403) return 'forbidden'
        if (error.status === 404) return 'notFound'
        if (error.status === 409) return 'ended'
    }

    return 'lost'
}

/**
 * The Admin's hidden, subscribe-only connection to a classroom (016 US3, research R4 and R11). Every
 * attempt, the first one and each Retry, asks the watch endpoint for a fresh pass; an old pass is never
 * reused. The pass itself is kept only inside the attempt and never logged.
 */
export function useWatchClassroom(classroomId: string) {
    const [attempt, setAttempt] = useState(0)
    const [status, setStatus] = useState<WatchStatus>('connecting')
    const [session, setSession] = useState<Omit<WatchClassroomResponse, 'accessToken' | 'serverUrl'> | null>(null)
    const [stage, setStage] = useState<StageSnapshot>(EMPTY_STAGE)
    const [canPlayAudio, setCanPlayAudio] = useState(true)
    const roomRef = useRef<Room | null>(null)
    const leavingRef = useRef(false)

    useEffect(() => {
        let cancelled = false
        const room = new Room({ adaptiveStream: true, dynacast: true })
        roomRef.current = room
        leavingRef.current = false

        const refresh = () => {
            if (!cancelled) setStage(snapshot(room))
        }

        room
            .on(RoomEvent.TrackSubscribed, refresh)
            .on(RoomEvent.TrackUnsubscribed, refresh)
            .on(RoomEvent.TrackUnpublished, refresh)
            .on(RoomEvent.TrackMuted, refresh)
            .on(RoomEvent.TrackUnmuted, refresh)
            .on(RoomEvent.ParticipantConnected, refresh)
            .on(RoomEvent.ParticipantDisconnected, refresh)
            .on(RoomEvent.ParticipantNameChanged, refresh)
            .on(RoomEvent.AudioPlaybackStatusChanged, () => {
                if (!cancelled) setCanPlayAudio(room.canPlaybackAudio)
            })
            .on(RoomEvent.Disconnected, (reason?: DisconnectReason) => {
                if (cancelled || leavingRef.current) return

                setStage(EMPTY_STAGE)
                setStatus(reason === DisconnectReason.ROOM_DELETED || reason === DisconnectReason.ROOM_CLOSED ? 'ended' : 'lost')
            })

        const connect = async () => {
            try {
                const pass = await liveClassesApi.watchClassroom(classroomId)

                if (cancelled) return

                const { accessToken, serverUrl, ...details } = pass
                setSession(details)

                await room.connect(serverUrl, accessToken, { autoSubscribe: true })

                if (cancelled) return

                setCanPlayAudio(room.canPlaybackAudio)
                setStatus('connected')
                refresh()
            } catch (error) {
                if (cancelled) return

                setStatus(statusForWatchError(error))
            }
        }

        void connect()

        return () => {
            cancelled = true
            room.removeAllListeners()
            void room.disconnect()

            if (roomRef.current === room) {
                roomRef.current = null
            }
        }
    }, [classroomId, attempt])

    /** Gets a fresh pass and connects again (contracts/classroom-watch-api.md "Retry"). */
    const retry = useCallback(() => {
        setStatus('connecting')
        setStage(EMPTY_STAGE)
        setAttempt(current => current + 1)
    }, [])

    /** Leaves the room on purpose: no "Connection lost" afterwards. */
    const disconnect = useCallback(() => {
        leavingRef.current = true
        setStage(EMPTY_STAGE)
        void roomRef.current?.disconnect()
    }, [])

    const startAudio = useCallback(async () => {
        const room = roomRef.current

        if (!room) return

        await room.startAudio()
        setCanPlayAudio(room.canPlaybackAudio)
    }, [])

    return { status, session, tiles: stage.tiles, audio: stage.audio, canPlayAudio, startAudio, retry, disconnect }
}
