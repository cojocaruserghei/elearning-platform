import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'

import { ConfirmDialog } from '../../../components/ui/ConfirmDialog'
import { StatusBadge } from '../../../components/ui/StatusBadge'
import { useToast } from '../../../components/ui/Toast'
import { formatDate } from '../../../lib/date-time'
import { getProblemMessageKey } from '../../../lib/problem-messages'
import { rosterDisplayStatus } from '../../enrollments/types'
import { useEnrollmentCommand, useUserEnrollments, type EnrollmentCommand } from '../hooks/use-user-profile'
import type { UserEnrollment } from '../types'

interface EnrollmentHistoryProps {
    userId: string
    userName: string
    /** Whether the caller manages this course: every course for Admins, their own for teachers. */
    canManage: (courseId: string) => boolean
}

/**
 * Every enrollment of the student, in every course (014 FR-010, FR-014). Remove on Active rows and Lift
 * block on removed rows, only where the caller manages the course; the server checks either way.
 */
export function EnrollmentHistory({ userId, userName, canManage }: EnrollmentHistoryProps) {
    const { t, i18n } = useTranslation()
    const { showToast } = useToast()
    const [pageNumber, setPageNumber] = useState(1)
    const { data, isLoading, isError, refetch } = useUserEnrollments(userId, pageNumber)
    const command = useEnrollmentCommand(userId)
    const [pending, setPending] = useState<(EnrollmentCommand & { courseTitle: string }) | null>(null)

    const actionFor = (enrollment: UserEnrollment): EnrollmentCommand['kind'] | null => {
        if (!canManage(enrollment.courseId) || enrollment.courseStatus === 'Archived') {
            return null
        }

        if (enrollment.status === 'Active') {
            return 'remove'
        }

        return enrollment.isBlocked ? 'liftBlock' : null
    }

    const close = () => {
        command.reset()
        setPending(null)
    }

    const items = data?.items ?? []

    return (
        <section aria-labelledby="enrollment-history-title" className="space-y-4">
            <h3 id="enrollment-history-title" className="text-lg font-semibold text-slate-900">
                {t('users.enrollments.title')}
            </h3>

            {isLoading && (
                <div className="space-y-2" aria-busy="true" aria-label={t('common.loading')}>
                    {[0, 1, 2].map(index => <div key={index} className="h-12 animate-pulse rounded-lg bg-slate-100" />)}
                </div>
            )}

            {isError && (
                <div role="alert" className="rounded-lg border border-red-200 bg-red-50 p-4 text-sm text-red-700">
                    {t('users.enrollments.loadError')}
                    <button type="button" onClick={() => refetch()} className="ml-3 font-medium underline">
                        {t('common.retry')}
                    </button>
                </div>
            )}

            {!isLoading && !isError && items.length === 0 && (
                <p className="rounded-lg border border-dashed border-slate-300 p-6 text-center text-sm text-slate-500">
                    {t('users.enrollments.empty')}
                </p>
            )}

            {items.length > 0 && (
                <div className="overflow-x-auto rounded-xl border border-slate-200">
                    <table className="min-w-full divide-y divide-slate-200 text-sm">
                        <thead className="bg-slate-50 text-left text-xs font-medium tracking-wide text-slate-500 uppercase">
                            <tr>
                                <th scope="col" className="px-4 py-3">{t('users.enrollments.course')}</th>
                                <th scope="col" className="px-4 py-3">{t('users.enrollments.courseStatus')}</th>
                                <th scope="col" className="px-4 py-3">{t('users.enrollments.status')}</th>
                                <th scope="col" className="px-4 py-3">{t('users.enrollments.enrolled')}</th>
                                <th scope="col" className="px-4 py-3">{t('users.enrollments.withdrawn')}</th>
                                <th scope="col" className="px-4 py-3"><span className="sr-only">{t('roster.columns.actions')}</span></th>
                            </tr>
                        </thead>
                        <tbody className="divide-y divide-slate-100 bg-white">
                            {items.map(enrollment => {
                                const action = actionFor(enrollment)

                                return (
                                    <tr key={enrollment.id}>
                                        <td className="px-4 py-3">
                                            <Link to={`/courses/${enrollment.courseId}`} className="font-medium text-slate-900 hover:underline">
                                                {enrollment.courseTitle}
                                            </Link>
                                        </td>
                                        <td className="px-4 py-3"><StatusBadge status={enrollment.courseStatus} /></td>
                                        <td className="px-4 py-3"><StatusBadge status={rosterDisplayStatus(enrollment)} /></td>
                                        <td className="px-4 py-3 text-slate-600">{formatDate(enrollment.enrolledAt, i18n.language)}</td>
                                        <td className="px-4 py-3 text-slate-600">
                                            {enrollment.withdrawnAt ? formatDate(enrollment.withdrawnAt, i18n.language) : '—'}
                                        </td>
                                        <td className="px-4 py-3 text-right">
                                            {action && (
                                                <button
                                                    type="button"
                                                    onClick={() => {
                                                        command.reset()
                                                        setPending({ kind: action, courseId: enrollment.courseId, courseTitle: enrollment.courseTitle })
                                                    }}
                                                    className={action === 'remove'
                                                        ? 'rounded-lg border border-red-200 px-3 py-1.5 text-xs font-medium text-red-600 hover:bg-red-50'
                                                        : 'rounded-lg border border-slate-300 px-3 py-1.5 text-xs font-medium text-slate-700 hover:bg-slate-50'}
                                                >
                                                    {t(`roster.actions.${action}`)}
                                                    <span className="sr-only">: {enrollment.courseTitle}</span>
                                                </button>
                                            )}
                                        </td>
                                    </tr>
                                )
                            })}
                        </tbody>
                    </table>
                </div>
            )}

            {(data?.totalPages ?? 0) > 1 && (
                <div className="flex items-center justify-between">
                    <p className="text-sm text-slate-500">
                        {t('courses.pagination', { currentPage: data!.pageNumber, totalPages: data!.totalPages })}
                    </p>
                    <div className="flex gap-2">
                        <button
                            type="button"
                            disabled={pageNumber <= 1}
                            onClick={() => setPageNumber(page => page - 1)}
                            className="rounded-lg border border-slate-300 px-3 py-1.5 text-sm text-slate-700 disabled:opacity-50"
                        >
                            {t('common.previous')}
                        </button>
                        <button
                            type="button"
                            disabled={pageNumber >= (data?.totalPages ?? 1)}
                            onClick={() => setPageNumber(page => page + 1)}
                            className="rounded-lg border border-slate-300 px-3 py-1.5 text-sm text-slate-700 disabled:opacity-50"
                        >
                            {t('common.next')}
                        </button>
                    </div>
                </div>
            )}

            {pending && (
                <ConfirmDialog
                    open
                    destructive={pending.kind === 'remove'}
                    title={t(`roster.confirm.${pending.kind}Title`)}
                    message={t(`users.enrollments.confirm.${pending.kind}`, { name: userName, course: pending.courseTitle })}
                    confirmLabel={t(`roster.actions.${pending.kind}`)}
                    pending={command.isPending}
                    error={command.isError
                        ? t(getProblemMessageKey(pending.kind === 'remove' ? 'removeStudent' : 'liftBlock', command.error))
                        : null}
                    onCancel={close}
                    onConfirm={() => command.mutate(pending, {
                        onSuccess: () => {
                            showToast(t(`roster.done.${pending.kind}`, { name: userName }))
                            close()
                        },
                    })}
                />
            )}
        </section>
    )
}
