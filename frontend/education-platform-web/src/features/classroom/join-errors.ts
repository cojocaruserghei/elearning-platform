import { ApiError } from '../../lib/api-client'

export type JoinFailure = 'noAccess' | 'removed' | 'notFound' | 'ended' | 'lost'

// The API's ProblemDetails title for a removed participant (ClassroomProblems.SendParticipantRemovedAsync).
const REMOVED_TITLE = 'You were removed from this classroom.'

/** Maps a failed join or classroom details call to the screen's state (017 contracts/sessions-and-chat-api.md). */
export function joinFailureOf(error: unknown): JoinFailure {
    if (!(error instanceof ApiError)) {
        return 'lost'
    }

    switch (error.status) {
        case 403: {
            const title = (error.responseBody as { title?: string } | undefined)?.title
            return title === REMOVED_TITLE ? 'removed' : 'noAccess'
        }
        case 404:
            return 'notFound'
        case 409:
            return 'ended'
        default:
            return 'lost'
    }
}
