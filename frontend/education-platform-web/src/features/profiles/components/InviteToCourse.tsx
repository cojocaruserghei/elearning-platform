import { useMemo, useState } from 'react'
import { useTranslation } from 'react-i18next'

import { ApiError } from '../../../lib/api-client'
import { getProblemMessageKey } from '../../../lib/problem-messages'
import type { Course } from '../../courses/types'
import { useSendInvitationToStudent } from '../hooks/use-invite-student'
import { useUserEnrollments } from '../hooks/use-user-profile'

interface InviteToCourseProps {
    studentId: string
    /** The teacher's own courses. */
    courses: Course[]
}

const STARTED_TEXT = 'Course has already started.'

function isCourseStarted(error: unknown): boolean {
    if (!(error instanceof ApiError) || error.status !== 409) {
        return false
    }

    const body = error.responseBody as { title?: unknown; detail?: unknown } | undefined

    return body?.detail === STARTED_TEXT || body?.title === STARTED_TEXT
}

/**
 * A teacher invites the student to another of their courses (014 US3, research R12): their Published
 * courses without the ones the student is active in, then 008's invitation. A started course shows
 * "This course has already started" and the picker stays open.
 */
export function InviteToCourse({ studentId, courses }: InviteToCourseProps) {
    const { t } = useTranslation()
    const [courseId, setCourseId] = useState('')
    const enrollments = useUserEnrollments(studentId, 1, 100)
    const invite = useSendInvitationToStudent(studentId)

    const choices = useMemo(() => {
        const active = new Set((enrollments.data?.items ?? [])
            .filter(enrollment => enrollment.status === 'Active')
            .map(enrollment => enrollment.courseId))

        return courses.filter(course => course.status === 'Published' && !active.has(course.id))
    }, [courses, enrollments.data])

    const outcome = invite.data?.results[0]?.outcome
    const error = invite.isError
        ? isCourseStarted(invite.error)
            ? t('users.invite.started')
            : t(getProblemMessageKey('sendInvitations', invite.error))
        : null

    return (
        <section aria-labelledby="invite-title" className="space-y-3 rounded-xl border border-slate-200 bg-white p-6">
            <h3 id="invite-title" className="text-lg font-semibold text-slate-900">{t('users.invite.title')}</h3>

            {choices.length === 0
                ? <p className="text-sm text-slate-500">{t('users.invite.noCourses')}</p>
                : (
                    <form
                        className="flex flex-col gap-3 sm:flex-row sm:items-end"
                        onSubmit={event => {
                            event.preventDefault()

                            if (courseId) {
                                invite.mutate(courseId)
                            }
                        }}
                    >
                        <label className="flex-1 text-sm">
                            <span className="mb-1 block font-medium text-slate-700">{t('users.invite.course')}</span>
                            <select
                                value={courseId}
                                onChange={event => {
                                    invite.reset()
                                    setCourseId(event.target.value)
                                }}
                                className="w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-700"
                            >
                                <option value="">{t('users.invite.choose')}</option>
                                {choices.map(course => <option key={course.id} value={course.id}>{course.title}</option>)}
                            </select>
                        </label>
                        <button
                            type="submit"
                            disabled={!courseId || invite.isPending}
                            className="rounded-lg bg-blue-600 px-4 py-2 text-sm font-medium text-white hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50"
                        >
                            {invite.isPending ? t('users.invite.sending') : t('users.invite.submit')}
                        </button>
                    </form>
                )}

            {outcome && (
                <p role="status" className="text-sm text-slate-700">{t(`invitations.outcomes.${outcome}`)}</p>
            )}

            {error && (
                <p role="alert" className="rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700">{error}</p>
            )}
        </section>
    )
}
