import type { RecordingChatMessage, RecordingListItem } from './types'

/** The messages sent at or before `currentTimeSeconds` into the recording, oldest first (research R8, R9). */
export function visibleMessages(messages: readonly RecordingChatMessage[], currentTimeSeconds: number): RecordingChatMessage[] {
    const limit = Math.max(0, currentTimeSeconds) * 1000
    return messages.filter(message => message.offsetMs <= limit)
}

/** `h:mm:ss` or `m:ss`. */
export function formatDuration(totalSeconds: number): string {
    const seconds = Math.max(0, Math.round(totalSeconds))
    const hours = Math.floor(seconds / 3600)
    const minutes = Math.floor((seconds % 3600) / 60)
    const rest = String(seconds % 60).padStart(2, '0')

    return hours > 0 ? `${hours}:${String(minutes).padStart(2, '0')}:${rest}` : `${minutes}:${rest}`
}

export type AuthFailureAction = 'refresh' | 'stop'

/**
 * The player's answer to an expired link (research R8): the first 401 or 403 refreshes the link; a second
 * one before any segment loads again stops playback.
 */
export function createLinkRefreshGuard() {
    let refreshing = false

    return {
        onAuthFailure(): AuthFailureAction {
            if (refreshing) {
                return 'stop'
            }

            refreshing = true
            return 'refresh'
        },
        onLoaded(): void {
            refreshing = false
        },
    }
}

/** True for an HTTP status that means the signed link has expired or is refused. */
export function isExpiredLinkStatus(status: number | undefined): boolean {
    return status === 401 || status === 403
}

/** Admins delete a recording once it is Ready or Failed (US3, research R12). */
export function canDeleteRecording(recording: RecordingListItem, isAdmin: boolean): boolean {
    return isAdmin && (recording.status === 'Ready' || recording.status === 'Failed')
}
