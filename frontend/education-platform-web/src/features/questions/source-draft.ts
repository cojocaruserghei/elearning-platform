import { getQuestionErrorCode, getQuestionErrorKey } from './question-errors'
import { parseRecordingTime } from './recording-time'
import type { QuestionSourceInput, QuestionSourceKind } from './types'

/** What the student has picked so far in the form. */
export interface SourceDraft {
    kind: QuestionSourceKind
    itemId: string | null
    /** Recording: as typed, and the length of the chosen one. */
    time: string
    durationSeconds: number | null
    /** Chat message: where it is. */
    classroomId: string | null
}

export interface SourceProblem {
    field: 'item' | 'time'
    /** A translation key. */
    key: string
}

export function newSourceDraft(kind: QuestionSourceKind): SourceDraft {
    return { kind, itemId: null, time: '', durationSeconds: null, classroomId: null }
}

/** What has to be fixed before the question can be sent. */
export function findSourceProblem(draft: SourceDraft | null): SourceProblem | null {
    if (draft === null) {
        return null
    }

    if (draft.itemId === null) {
        return { field: 'item', key: 'questions.source.missingItem' }
    }

    if (draft.kind !== 'Recording' || draft.time.trim() === '') {
        return null
    }

    const seconds = parseRecordingTime(draft.time)
    if (seconds === null) {
        return { field: 'time', key: 'questions.source.timeFormat' }
    }

    return seconds > (draft.durationSeconds ?? 0)
        ? { field: 'time', key: 'questions.errors.sourceTimeTooLong' }
        : null
}

/** The source to send, from a draft without problems. */
export function toSourceInput(draft: SourceDraft | null): QuestionSourceInput | null {
    if (draft === null || draft.itemId === null) {
        return null
    }

    const timeSeconds = draft.kind === 'Recording' ? parseRecordingTime(draft.time) : null

    return { kind: draft.kind, itemId: draft.itemId, ...(timeSeconds !== null && { timeSeconds }) }
}

/** Set when the API refused the source, not the text. */
export function sourceProblemOf(error: unknown): SourceProblem | null {
    switch (getQuestionErrorCode(error)) {
        case 'InvalidSource':
            return { field: 'item', key: getQuestionErrorKey(error) }
        case 'InvalidSourceTime':
            return { field: 'time', key: getQuestionErrorKey(error) }
        default:
            return null
    }
}
