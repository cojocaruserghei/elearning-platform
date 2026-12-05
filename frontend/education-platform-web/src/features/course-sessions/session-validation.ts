import { toUtcIso } from '../../lib/date-time'

export const SESSION_TITLE_MAX_LENGTH = 200
export const SESSION_DESCRIPTION_MAX_LENGTH = 4000
export const CHANGE_REASON_MAX_LENGTH = 500

/** The session form as the user edits it (data-model.md SessionFormValues). */
export interface SessionFormValues {
    title: string
    description: string
    startsAtLocal: string
    endsAtLocal: string
}

export type SessionFormErrors = Partial<Record<keyof SessionFormValues, string>>

interface ValidateOptions {
    /** False when editing only the title and description of a planned session. */
    withTimes: boolean
}

/** Client validation matching 003 (data-model.md SessionFormValues). Errors are translation keys. */
export function validateSessionForm(
    values: SessionFormValues,
    now: Date,
    { withTimes }: ValidateOptions = { withTimes: true },
): SessionFormErrors {
    const errors: SessionFormErrors = {}
    const title = values.title.trim()

    if (title.length === 0) {
        errors.title = 'sessions.form.errors.titleRequired'
    } else if (title.length > SESSION_TITLE_MAX_LENGTH) {
        errors.title = 'sessions.form.errors.titleTooLong'
    }

    if (values.description.length > SESSION_DESCRIPTION_MAX_LENGTH) {
        errors.description = 'sessions.form.errors.descriptionTooLong'
    }

    if (withTimes) {
        Object.assign(errors, validateTimes(values.startsAtLocal, values.endsAtLocal, now))
    }

    return errors
}

/** Start and end rules shared by planning and rescheduling. */
export function validateTimes(startsAtLocal: string, endsAtLocal: string, now: Date): SessionFormErrors {
    const errors: SessionFormErrors = {}
    const startsAt = toUtcIso(startsAtLocal)
    const endsAt = toUtcIso(endsAtLocal)

    if (!startsAt) {
        errors.startsAtLocal = 'sessions.form.errors.startRequired'
    } else if (new Date(startsAt).getTime() < now.getTime()) {
        errors.startsAtLocal = 'sessions.form.errors.startInPast'
    }

    if (!endsAt) {
        errors.endsAtLocal = 'sessions.form.errors.endRequired'
    } else if (startsAt && new Date(endsAt).getTime() <= new Date(startsAt).getTime()) {
        errors.endsAtLocal = 'sessions.form.errors.endBeforeStart'
    }

    return errors
}

/** The reschedule and cancel reason (data-model.md ChangeReason.reason, 003 FR-014). */
export function validateChangeReason(reason: string): string | null {
    const trimmed = reason.trim()

    if (trimmed.length === 0) {
        return 'sessions.reason.errors.required'
    }

    if (trimmed.length > CHANGE_REASON_MAX_LENGTH) {
        return 'sessions.reason.errors.tooLong'
    }

    return null
}
