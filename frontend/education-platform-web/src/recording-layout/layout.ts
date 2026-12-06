// Spec 013 contracts/recordings-ui.md "Layout page": which tiles the recording shows. Pure, so it is
// unit tested apart from LiveKit (research R15).

export const MODERATOR_ROLE = 'moderator'

export interface LayoutParticipant {
    identity: string
    name: string
    /** The `role` participant attribute from the join token (research R6). */
    role?: string
    /** Egress's own hidden participant, or this page. Never drawn. */
    isRecorder: boolean
    hasCamera: boolean
    hasScreenShare: boolean
}

export type TileSource = 'camera' | 'screen' | 'placeholder'

export interface LayoutTile {
    key: string
    identity: string
    name: string
    source: TileSource
    /** The student screen share: two columns and two rows. */
    large: boolean
}

export type RecordingLayout =
    | { kind: 'fullscreen'; tile: LayoutTile }
    | { kind: 'grid'; columns: number; tiles: LayoutTile[] }
    | { kind: 'empty' }

function cameraTile(participant: LayoutParticipant): LayoutTile {
    return {
        key: `${participant.identity}:camera`,
        identity: participant.identity,
        name: participant.name,
        source: participant.hasCamera ? 'camera' : 'placeholder',
        large: false,
    }
}

function screenTile(participant: LayoutParticipant, large: boolean): LayoutTile {
    return {
        key: `${participant.identity}:screen`,
        identity: participant.identity,
        name: participant.name,
        source: 'screen',
        large,
    }
}

/** Columns for `cells` grid cells: the smallest square grid that fits them, at least 1. */
export function gridColumns(cells: number): number {
    return Math.max(1, Math.ceil(Math.sqrt(cells)))
}

/**
 * 1. A moderator shares a screen: that screen fills the frame.
 * 2. Otherwise a student shares a screen: it is the largest tile, first, with every camera after it.
 * 3. Otherwise an equal grid of cameras; participants without video get a name tile.
 * Moderators come first, then everyone in the given (join) order. The recorder is never drawn.
 */
export function computeLayout(participants: readonly LayoutParticipant[]): RecordingLayout {
    const visible = participants.filter((participant) => !participant.isRecorder)
    const ordered = [
        ...visible.filter((participant) => participant.role === MODERATOR_ROLE),
        ...visible.filter((participant) => participant.role !== MODERATOR_ROLE),
    ]

    const moderatorShare = ordered.find(
        (participant) => participant.role === MODERATOR_ROLE && participant.hasScreenShare,
    )
    if (moderatorShare) {
        return { kind: 'fullscreen', tile: screenTile(moderatorShare, false) }
    }

    if (ordered.length === 0) {
        return { kind: 'empty' }
    }

    const studentShare = ordered.find((participant) => participant.hasScreenShare)
    const tiles = [
        ...(studentShare ? [screenTile(studentShare, true)] : []),
        ...ordered.map(cameraTile),
    ]
    const cells = tiles.length + (studentShare ? 3 : 0)

    return { kind: 'grid', columns: Math.max(studentShare ? 2 : 1, gridColumns(cells)), tiles }
}

/** What the page needs from a LiveKit audio track. */
export interface AttachableAudioTrack {
    attach(): HTMLMediaElement
}

/** Plays an audio track: egress records only what the page plays, so it is never muted. */
export function playAudioTrack(track: AttachableAudioTrack, container: HTMLElement): HTMLMediaElement {
    const element = track.attach()
    element.muted = false
    element.autoplay = true
    element.volume = 1
    container.appendChild(element)
    return element
}
