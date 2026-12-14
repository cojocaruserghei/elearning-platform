import { ApiError } from '../../lib/api-client'

/** The codes of contracts/questions-api.md, in `extensions.error`. */
const keys: Record<string, string> = {
    NotFound: 'questions.errors.gone',
    NotEnrolled: 'questions.errors.notEnrolled',
    CourseNotPublished: 'questions.errors.notPublished',
    CourseArchived: 'questions.errors.archived',
    TooManyWaiting: 'questions.errors.tooManyWaiting',
    TooManyInRow: 'questions.errors.tooManyInRow',
    NewMessage: 'questions.errors.newMessage',
    StudentNotEnrolled: 'questions.errors.studentLeft',
    HasReply: 'questions.errors.hasReply',
    NotYourReply: 'questions.errors.notYourReply',
    InvalidSource: 'questions.errors.invalidSource',
    InvalidSourceTime: 'questions.errors.sourceTimeTooLong',
}

export function getQuestionErrorCode(error: unknown): string | null {
    const code = error instanceof ApiError
        ? (error.responseBody as { error?: unknown } | null | undefined)?.error
        : null

    return typeof code === 'string' ? code : null
}

/** The message for a failed question request; server text is never shown. */
export function getQuestionErrorKey(error: unknown): string {
    if (!(error instanceof ApiError)) {
        return 'common.unexpectedError'
    }

    const code = getQuestionErrorCode(error)
    if (code !== null && Object.hasOwn(keys, code)) {
        return keys[code]!
    }

    switch (error.status) {
        case 400:
            return 'errors.validation'
        case 404:
            return 'questions.errors.gone'
        case 429:
            return 'errors.tooManyRequests'
        default:
            return 'common.unexpectedError'
    }
}

/** 404: the question is gone, or it isn't the viewer's to see. */
export function isQuestionGone(error: unknown): boolean {
    return error instanceof ApiError && error.status === 404
}
