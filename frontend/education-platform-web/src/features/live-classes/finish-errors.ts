import { ApiError } from '../../lib/api-client'
import { getProblemMessageKey } from '../../lib/problem-messages'

// 016 contracts/live-sessions-api.md "Finish": how the Live classes page reads a failed Finish.

export type FinishErrorKind = 'alreadyEnded' | 'forbidden' | 'problem'

export interface FinishErrorOutcome {
    kind: FinishErrorKind
    /** A translation key for 'problem' and 'forbidden'. */
    messageKey: string | null
}

const NOT_LIVE_TITLE = 'Session cannot be completed.'

function problemTitle(error: ApiError): string | null {
    const body = error.responseBody

    if (typeof body !== 'object' || body === null) {
        return null
    }

    const title = (body as { title?: unknown }).title

    return typeof title === 'string' ? title.trim() : null
}

export function classifyFinishError(error: unknown): FinishErrorOutcome {
    if (error instanceof ApiError) {
        // The session or course is gone, or the session is no longer live: someone else ended it.
        if (error.status === 404 || (error.status === 409 && problemTitle(error) === NOT_LIVE_TITLE)) {
            return { kind: 'alreadyEnded', messageKey: null }
        }

        if (error.status === 403) {
            return { kind: 'forbidden', messageKey: 'errors.forbidden' }
        }
    }

    return { kind: 'problem', messageKey: getProblemMessageKey('completeSession', error) }
}

/**
 * Whether a failed Finish should stay silent: this tab has just finished the same session, so a second
 * request's 404 or 409 only confirms it (spec edge case "double click").
 */
export function isIgnoredFinishError(error: unknown, sessionId: string, finishedHere: ReadonlySet<string>): boolean {
    return finishedHere.has(sessionId) && classifyFinishError(error).kind === 'alreadyEnded'
}
