import { useCallback, useEffect, useRef, useState } from 'react'
import {
    DisconnectReason,
    Room,
    RoomEvent,
    Track,
    type Participant,
    type RemoteAudioTrack,
    type VideoTrack,
} from 'livekit-client'

import type { JoinClassroomResponse } from '../types'
import type { DeviceChoice } from './use-device-preview'

export type RoomStatus = 'connecting' | 'connected' | 'reconnecting' | 'lost' | 'otherTab' | 'ended' | 'removed'

/** One tile of the stage: a camera (or avatar when there is none) or a screen share. */
export interface StageTile {
    key: string
    identity: string
    name: string
    isLocal: boolean
    isScreenShare: boolean
    isTeacher: boolean
    /** The teacher allowed this participant to use camera and microphone. */
    isApproved: boolean
    joinedAt: number
    track: VideoTrack | null
    microphoneMuted: boolean
    isSpeaking: boolean
}

export interface StageAudio {
    key: string
    track: RemoteAudioTrack
}

interface Snapshot {
    tiles: StageTile[]
    audio: StageAudio[]
    cameraOn: boolean
    microphoneOn: boolean
    screenOn: boolean
    canPublish: boolean
}

// The recording layout reads the same attribute (013 research R6).
const ROLE_ATTRIBUTE = 'role'
const MODERATOR_ROLE = 'moderator'
const OBSERVER_PREFIX = 'observer-'

function tilesOf(participant: Participant, isLocal: boolean, isApproved: boolean): StageTile[] {
    const base = {
        identity: participant.identity,
        name: participant.name || participant.identity,
        isLocal,
        isTeacher: participant.attributes[ROLE_ATTRIBUTE] === MODERATOR_ROLE,
        isApproved,
        joinedAt: participant.joinedAt?.getTime() ?? 0,
        microphoneMuted: !participant.isMicrophoneEnabled,
        isSpeaking: participant.isSpeaking,
    }

    const camera = participant.getTrackPublication(Track.Source.Camera)
    const screen = participant.getTrackPublication(Track.Source.ScreenShare)
    const tiles: StageTile[] = [{
        ...base,
        key: `${participant.identity}:camera`,
        isScreenShare: false,
        track: camera?.track && !camera.isMuted ? camera.track as VideoTrack : null,
    }]

    if (screen?.track && !screen.isMuted) {
        tiles.push({ ...base, key: `${participant.identity}:screen`, isScreenShare: true, track: screen.track as VideoTrack })
    }

    return tiles
}

function snapshotOf(room: Room, canPublish: boolean): Snapshot {
    const tiles: StageTile[] = tilesOf(room.localParticipant, true, canPublish)
    const audio: StageAudio[] = []

    for (const participant of room.remoteParticipants.values()) {
        // Admin observers are hidden from the room (016 research R4).
        if (participant.identity.startsWith(OBSERVER_PREFIX)) continue

        // A student the teacher allowed gets canPublish from the server (SetParticipantMediaPermission).
        tiles.push(...tilesOf(participant, false, participant.permissions?.canPublish ?? false))

        for (const publication of participant.audioTrackPublications.values()) {
            if (publication.track && !publication.isMuted) {
                audio.push({ key: `${participant.identity}:${publication.trackSid}`, track: publication.track as RemoteAudioTrack })
            }
        }
    }

    const local = room.localParticipant

    return {
        tiles,
        audio,
        cameraOn: local.isCameraEnabled,
        microphoneOn: local.isMicrophoneEnabled,
        screenOn: local.isScreenShareEnabled,
        canPublish,
    }
}

const EMPTY: Snapshot = { tiles: [], audio: [], cameraOn: false, microphoneOn: false, screenOn: false, canPublish: false }

function statusForDisconnect(reason?: DisconnectReason): RoomStatus {
    switch (reason) {
        case DisconnectReason.DUPLICATE_IDENTITY:
            return 'otherTab'
        case DisconnectReason.ROOM_DELETED:
        case DisconnectReason.ROOM_CLOSED:
            return 'ended'
        case DisconnectReason.PARTICIPANT_REMOVED:
            return 'removed'
        default:
            return 'lost'
    }
}

/** Errors from a cancelled screen picker or a refused device are not failures of the room. */
async function quietly(action: () => Promise<unknown>): Promise<void> {
    try {
        await action()
    } catch {
        // The button state comes from the snapshot, so it shows what really happened.
    }
}

/**
 * The classroom's LiveKit room (017 research R2): connects with the pass from the join call, publishes the
 * devices chosen on pre-join when allowed, follows publishing permission changes (unpublishing everything
 * when it is taken away, FR-017), and reports why it disconnected. Adaptive stream pauses video that is
 * not attached to a tile on the current page (SC-004). The pass is never logged or kept after the attempt.
 */
export function useLivekitRoom(join: JoinClassroomResponse | null, devices: DeviceChoice) {
    const [status, setStatus] = useState<RoomStatus>('connecting')
    const [snapshot, setSnapshot] = useState<Snapshot>(EMPTY)
    const [canPlayAudio, setCanPlayAudio] = useState(true)
    const roomRef = useRef<Room | null>(null)
    const leavingRef = useRef(false)
    const devicesRef = useRef(devices)

    useEffect(() => {
        devicesRef.current = devices
    }, [devices])

    useEffect(() => {
        if (!join) {
            return undefined
        }

        let cancelled = false
        let canPublish = join.canPublishMedia
        leavingRef.current = false

        const room = new Room({
            adaptiveStream: true,
            dynacast: true,
            publishDefaults: { simulcast: true },
        })
        roomRef.current = room

        const refresh = () => {
            if (!cancelled) setSnapshot(snapshotOf(room, canPublish))
        }

        const unpublishAll = async () => {
            for (const publication of room.localParticipant.trackPublications.values()) {
                if (publication.track) {
                    await quietly(() => room.localParticipant.unpublishTrack(publication.track!))
                }
            }
        }

        room
            .on(RoomEvent.TrackSubscribed, refresh)
            .on(RoomEvent.TrackUnsubscribed, refresh)
            .on(RoomEvent.TrackPublished, refresh)
            .on(RoomEvent.TrackUnpublished, refresh)
            .on(RoomEvent.TrackMuted, refresh)
            .on(RoomEvent.TrackUnmuted, refresh)
            .on(RoomEvent.LocalTrackPublished, refresh)
            .on(RoomEvent.LocalTrackUnpublished, refresh)
            .on(RoomEvent.ParticipantConnected, refresh)
            .on(RoomEvent.ParticipantDisconnected, refresh)
            .on(RoomEvent.ParticipantNameChanged, refresh)
            .on(RoomEvent.ParticipantAttributesChanged, refresh)
            .on(RoomEvent.ActiveSpeakersChanged, refresh)
            .on(RoomEvent.ParticipantPermissionsChanged, (_previous, participant) => {
                if (participant !== room.localParticipant) {
                    refresh()
                    return
                }

                const next = room.localParticipant.permissions?.canPublish ?? false

                if (canPublish && !next) {
                    void unpublishAll().then(refresh)
                }

                canPublish = next
                refresh()
            })
            .on(RoomEvent.AudioPlaybackStatusChanged, () => {
                if (!cancelled) setCanPlayAudio(room.canPlaybackAudio)
            })
            .on(RoomEvent.Reconnecting, () => {
                if (!cancelled) setStatus('reconnecting')
            })
            .on(RoomEvent.Reconnected, () => {
                if (!cancelled) setStatus('connected')
            })
            .on(RoomEvent.Disconnected, (reason?: DisconnectReason) => {
                if (cancelled || leavingRef.current) return

                setSnapshot(EMPTY)
                setStatus(statusForDisconnect(reason))
            })

        const connect = async () => {
            try {
                await room.connect(join.serverUrl, join.accessToken, { autoSubscribe: true })

                if (cancelled) return

                setCanPlayAudio(room.canPlaybackAudio)
                setStatus('connected')
                refresh()

                const chosen = devicesRef.current

                if (canPublish) {
                    if (chosen.cameraOn) {
                        await quietly(() => room.localParticipant.setCameraEnabled(true, chosen.cameraId ? { deviceId: chosen.cameraId } : undefined))
                    }

                    if (chosen.microphoneOn) {
                        await quietly(() => room.localParticipant.setMicrophoneEnabled(true, chosen.microphoneId ? { deviceId: chosen.microphoneId } : undefined))
                    }
                }

                refresh()
            } catch {
                if (!cancelled) setStatus('lost')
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
    }, [join])

    const toggleCamera = useCallback(async () => {
        const room = roomRef.current
        if (!room) return

        const local = room.localParticipant
        const { cameraId } = devicesRef.current
        await quietly(() => local.setCameraEnabled(!local.isCameraEnabled, cameraId ? { deviceId: cameraId } : undefined))
        setSnapshot(current => ({ ...current, ...snapshotOf(room, current.canPublish) }))
    }, [])

    const toggleMicrophone = useCallback(async () => {
        const room = roomRef.current
        if (!room) return

        const local = room.localParticipant
        const { microphoneId } = devicesRef.current
        await quietly(() => local.setMicrophoneEnabled(!local.isMicrophoneEnabled, microphoneId ? { deviceId: microphoneId } : undefined))
        setSnapshot(current => ({ ...current, ...snapshotOf(room, current.canPublish) }))
    }, [])

    const toggleScreenShare = useCallback(async () => {
        const room = roomRef.current
        if (!room) return

        const local = room.localParticipant
        await quietly(() => local.setScreenShareEnabled(!local.isScreenShareEnabled, { audio: false }))
        setSnapshot(current => ({ ...current, ...snapshotOf(room, current.canPublish) }))
    }, [])

    const startAudio = useCallback(async () => {
        const room = roomRef.current
        if (!room) return

        await quietly(() => room.startAudio())
        setCanPlayAudio(room.canPlaybackAudio)
    }, [])

    /** Leaves on purpose (Leave, Finish, removal): no "Connection lost" afterwards. */
    const disconnect = useCallback(() => {
        leavingRef.current = true
        setSnapshot(EMPTY)
        void roomRef.current?.disconnect()
    }, [])

    return {
        status: join ? status : 'connecting' as RoomStatus,
        ...snapshot,
        canPlayAudio,
        toggleCamera,
        toggleMicrophone,
        toggleScreenShare,
        startAudio,
        disconnect,
    }
}
