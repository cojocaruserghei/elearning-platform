import { ApiError } from '../../lib/api-client'

interface ValidationProblem {
    errors?: Record<string, string[]>
    error?: string
}

/** Field errors from a 400 ValidationProblemDetails, keyed by lower-case field name. */
export function fieldErrors(error: unknown): Record<string, string[]> {
    if (!(error instanceof ApiError) || error.status !== 400) {
        return {}
    }

    const errors = (error.responseBody as ValidationProblem | undefined)?.errors ?? {}

    return Object.fromEntries(
        Object.entries(errors).map(([key, messages]) => [key.toLowerCase(), messages]),
    )
}

/** The `extensions.error` code of a ProblemDetails response, such as `ContentMismatch`. */
export function errorCode(error: unknown): string | undefined {
    return error instanceof ApiError
        ? (error.responseBody as ValidationProblem | undefined)?.error
        : undefined
}
