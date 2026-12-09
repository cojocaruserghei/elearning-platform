/** Tiles on one page of the stage (017 contracts/classroom-ui.md "In the room"). */
export const TILES_PER_PAGE = 9

export interface OrderableTile {
    key: string
    isScreenShare: boolean
    isTeacher: boolean
    /** When the participant joined, in ms; earlier first. */
    joinedAt: number
}

/** What decides whether a camera tile is on the stage. */
export interface StageCandidate {
    isScreenShare: boolean
    isTeacher: boolean
    /** The teacher allowed this participant's camera and microphone. */
    isApproved: boolean
}

/**
 * Like a meeting with a presenter: the stage shows the teacher, every screen share and the students the
 * teacher allowed (usually after a raised hand). The other students stay in the participants list only.
 */
export function stageTiles<T extends StageCandidate>(tiles: readonly T[]): T[] {
    return tiles.filter(tile => tile.isTeacher || tile.isScreenShare || tile.isApproved)
}

function rank(tile: OrderableTile): number {
    if (tile.isScreenShare) return 0
    if (tile.isTeacher) return 1
    return 2
}

/** Screen shares first, then the teacher, then the others by join time. */
export function orderTiles<T extends OrderableTile>(tiles: readonly T[]): T[] {
    return [...tiles].sort((a, b) =>
        rank(a) - rank(b)
        || a.joinedAt - b.joinedAt
        || a.key.localeCompare(b.key))
}

export function pageCount(total: number, perPage = TILES_PER_PAGE): number {
    return Math.max(1, Math.ceil(total / perPage))
}

/** The tiles of one page (0-based); an out-of-range page falls back to the last one. */
export function tilesOnPage<T>(tiles: readonly T[], page: number, perPage = TILES_PER_PAGE): T[] {
    const last = pageCount(tiles.length, perPage) - 1
    const current = Math.min(Math.max(0, page), last)

    return tiles.slice(current * perPage, (current + 1) * perPage)
}
