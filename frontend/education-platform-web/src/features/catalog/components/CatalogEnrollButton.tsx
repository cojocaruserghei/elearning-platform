import { useState } from 'react'
import { CircleCheck, Video } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'

import { ApiError } from '../../../lib/api-client'
import { withReturnTo } from '../../../lib/return-to'
import { useEnrollInCourse } from '../../enrollments/hooks/use-enroll-in-course'
import { useEnrollState } from '../hooks/use-enroll-state'

interface CatalogEnrollButtonProps {
    courseId: string
    /** The token of the invitation link the page was opened from (008 US2). */
    invitationToken?: string | null
}

const primaryButton =
    'inline-flex items-center justify-center rounded-lg bg-indigo-600 px-4 py-2.5 text-sm font-semibold text-white transition hover:bg-indigo-700 disabled:cursor-not-allowed disabled:opacity-60'

const secondaryButton =
    'inline-flex items-center justify-center rounded-lg border border-slate-200 bg-white px-4 py-2.5 text-sm font-medium text-slate-700 hover:bg-slate-50'

const INVITATION_NOT_VALID = 'This invitation is no longer valid.'
const INVITATION_OTHER_EMAIL = 'This invitation is for another email address.'

function problemDetail(error: unknown): string | undefined {
    return error instanceof ApiError
        ? (error.responseBody as { detail?: string } | undefined)?.detail
        : undefined
}

/** Maps 002's 409 titles, and 008's invitation details, to translated messages. */
function enrollErrorKey(error: unknown): string {
    if (!(error instanceof ApiError)) {
        return 'catalog.enroll.error'
    }

    const detail = problemDetail(error)

    if (detail === INVITATION_NOT_VALID) {
        return 'invitations.errors.notValid'
    }

    if (detail === INVITATION_OTHER_EMAIL) {
        return 'invitations.errors.otherEmail'
    }

    const title = (error.responseBody as { title?: string } | undefined)?.title

    if (error.status === 404 || title === 'Course is not available for enrollment.') {
        return 'catalog.enroll.notAvailable'
    }

    if (title === 'You were removed from this course.') {
        return 'catalog.enroll.removed'
    }

    if (title === 'Already enrolled.') {
        return 'catalog.enroll.alreadyEnrolled'
    }

    return 'catalog.enroll.error'
}

function RecordingNotice() {
    const { t } = useTranslation()

    return (
        <p className="flex items-start gap-2 text-sm text-slate-600">
            <Video size={16} aria-hidden="true" className="mt-0.5 shrink-0 text-slate-400" />
            {t('catalog.enroll.recordingNotice')}
        </p>
    )
}

/** The enroll call to action on a catalog course page (006 User Story 3, FR-011). */
export function CatalogEnrollButton({ courseId, invitationToken = null }: CatalogEnrollButtonProps) {
    const { t } = useTranslation()
    const state = useEnrollState(courseId)
    const enroll = useEnrollInCourse()
    const [confirming, setConfirming] = useState(false)
    // Cleared when the student chooses to enroll without an invitation that is no longer valid.
    const [useInvitation, setUseInvitation] = useState(true)
    const token = useInvitation ? invitationToken : null

    // 008: Log in and Register come back to the full link, invitation included.
    const here = invitationToken
        ? `/catalog/${courseId}?invitation=${encodeURIComponent(invitationToken)}`
        : `/catalog/${courseId}`
    const invitationNotValid = enroll.isError && problemDetail(enroll.error) === INVITATION_NOT_VALID

    if (state === 'staff') {
        return null
    }

    if (state === 'loading') {
        return <div className="h-11 w-40 animate-pulse rounded-lg bg-slate-200" aria-label={t('common.loading')} />
    }

    if (state === 'guest') {
        return (
            <div className="space-y-2">
                <Link to={withReturnTo('/login', here)} className={primaryButton}>
                    {t('catalog.enroll.logInToEnroll')}
                </Link>
                <p className="text-sm text-slate-500">
                    {t('catalog.enroll.noAccount')}{' '}
                    <Link
                        to={withReturnTo('/register', here)}
                        className="font-medium text-indigo-600 hover:text-indigo-800"
                    >
                        {t('catalog.signUp')}
                    </Link>
                </p>
            </div>
        )
    }

    if (state === 'enrolled') {
        return (
            <div className="space-y-3" role="status">
                <p className="inline-flex items-center gap-2 rounded-lg bg-emerald-50 px-4 py-2.5 text-sm font-semibold text-emerald-700">
                    <CircleCheck size={18} aria-hidden="true" />
                    {enroll.isSuccess ? t('catalog.enroll.enrolled') : t('catalog.enroll.alreadyEnrolled')}
                </p>
                {enroll.isSuccess && <RecordingNotice />}
            </div>
        )
    }

    // 002 FR-006d: a usable invitation lifts the removal block, so the student may try with it.
    if (state === 'removed' && !token) {
        return (
            <div className="space-y-2">
                <button type="button" disabled className={primaryButton}>
                    {t('catalog.enroll.removed')}
                </button>
                <p className="text-sm text-slate-500">{t('catalog.enroll.removedHint')}</p>
            </div>
        )
    }

    if (state === 'error') {
        return <p role="alert" className="text-sm text-red-700">{t('catalog.enroll.stateError')}</p>
    }

    if (!confirming) {
        return (
            <button type="button" onClick={() => setConfirming(true)} className={primaryButton}>
                {t('catalog.enroll.enroll')}
            </button>
        )
    }

    return (
        <div className="max-w-md space-y-4 rounded-xl border border-indigo-200 bg-indigo-50/50 p-4">
            <p className="font-medium text-slate-900">{t('catalog.enroll.confirmTitle')}</p>
            <RecordingNotice />

            {enroll.isError && (
                <p role="alert" className="text-sm text-red-700">{t(enrollErrorKey(enroll.error))}</p>
            )}

            {invitationNotValid && state === 'can-enroll' && (
                <button
                    type="button"
                    onClick={() => {
                        enroll.reset()
                        setUseInvitation(false)
                    }}
                    className="text-sm font-medium text-indigo-600 hover:text-indigo-800"
                >
                    {t('invitations.enroll.withoutInvitation')}
                </button>
            )}

            <div className="flex flex-wrap gap-3">
                <button
                    type="button"
                    onClick={() => enroll.mutate({ courseId, invitationToken: token })}
                    disabled={enroll.isPending}
                    className={primaryButton}
                >
                    {enroll.isPending ? t('catalog.enroll.enrolling') : t('catalog.enroll.confirm')}
                </button>
                <button
                    type="button"
                    onClick={() => {
                        enroll.reset()
                        setConfirming(false)
                    }}
                    disabled={enroll.isPending}
                    className={secondaryButton}
                >
                    {t('catalog.enroll.cancel')}
                </button>
            </div>
        </div>
    )
}
