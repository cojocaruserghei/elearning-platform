/** Why the camera or microphone can't be used (017 research R2). */
export type DeviceProblem = 'denied' | 'busy' | 'missing'

/** Maps a `getUserMedia` error to the message the pre-join screen shows; null for anything else. */
export function deviceProblemOf(error: unknown): DeviceProblem | null {
    const name = error instanceof Error || error instanceof DOMException ? error.name : null

    switch (name) {
        case 'NotAllowedError':
        case 'PermissionDeniedError':
        case 'SecurityError':
            return 'denied'
        case 'NotReadableError':
        case 'TrackStartError':
        case 'AbortError':
            return 'busy'
        case 'NotFoundError':
        case 'DevicesNotFoundError':
        case 'OverconstrainedError':
            return 'missing'
        default:
            return null
    }
}

/** A hub user id (with dashes) as the LiveKit identity the join token uses (`Guid.ToString("N")`). */
export function livekitIdentityOf(userId: string): string {
    return userId.replaceAll('-', '').toLowerCase()
}
