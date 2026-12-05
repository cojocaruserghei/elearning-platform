import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { UserPlus } from 'lucide-react'

import { ConfirmDialog } from '../../../components/ui/ConfirmDialog'
import { StatusBadge } from '../../../components/ui/StatusBadge'
import { useToast } from '../../../components/ui/Toast'
import { formatDate } from '../../../lib/date-time'
import { getProblemMessageKey } from '../../../lib/problem-messages'
import { useCourseSessions } from '../../course-sessions/hooks/use-course-sessions'
import type { CourseStatus } from '../../courses/types'
import { useCourseInvitations } from '../hooks/use-course-invitations'
import { useRevokeInvitation } from '../hooks/use-invitation-mutations'
import { INVITATION_STATUSES, type CourseInvitationListItem, type InvitationStatus } from '../types'
import { InviteDialog } from './InviteDialog'

interface InvitationsTabProps {
    courseId: string
    courseStatus: CourseStatus
}

/**
 * The course teacher's Invitations tab (008 US1, US4): invite while the course is open, and track or
 * revoke what was sent. Invitations can be sent only while the course is Published and no session
 * has started (FR-002).
 */
export function InvitationsTab({ courseId, courseStatus }: InvitationsTabProps) {
    const { t, i18n } = useTranslation()
    const { showToast } = useToast()
    const [inviting, setInviting] = useState(false)
    const [status, setStatus] = useState<InvitationStatus | null>(null)
    const [pageNumber, setPageNumber] = useState(1)
    const [revoking, setRevoking] = useState<CourseInvitationListItem | null>(null)
    const sessions = useCourseSessions(courseId)
    const { data, isLoading, isError, refetch } = useCourseInvitations(courseId, status, pageNumber)
    const revoke = useRevokeInvitation(courseId)

    const started = (sessions.data ?? []).some(session => session.status === 'Live' || session.status === 'Completed')
    const closedKey = courseStatus !== 'Published'
        ? 'invitations.tab.closedNotPublished'
        : started ? 'invitations.tab.closedStarted' : null
    const items = data?.items ?? []

    const recipient = (item: CourseInvitationListItem) =>
        item.recipientKind === 'email' ? item.email : item.studentDisplayName ?? t('invitations.results.student')

    const closeRevoke = () => {
        revoke.reset()
        setRevoking(null)
    }

    return (
        <div className="space-y-6">
            <div className="flex flex-col gap-3 rounded-xl border border-slate-200 bg-white p-5 sm:flex-row sm:items-center sm:justify-between">
                <div>
                    <h3 className="font-semibold text-slate-900">{t('invitations.tab.title')}</h3>
                    <p className="mt-1 text-sm text-slate-600">
                        {closedKey ? t(closedKey) : t('invitations.tab.description')}
                    </p>
                </div>
                {!closedKey && (
                    <button
                        type="button"
                        onClick={() => setInviting(true)}
                        disabled={sessions.isLoading}
                        className="inline-flex shrink-0 items-center justify-center gap-2 rounded-lg bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-700 disabled:opacity-50"
                    >
                        <UserPlus aria-hidden="true" className="size-4" />
                        {t('invitations.tab.invite')}
                    </button>
                )}
            </div>

            <div className="flex items-center gap-3">
                <label htmlFor="invitation-status-filter" className="text-sm font-medium text-slate-700">
                    {t('invitations.list.filter')}
                </label>
                <select
                    id="invitation-status-filter"
                    value={status ?? ''}
                    onChange={event => {
                        setStatus((event.target.value || null) as InvitationStatus | null)
                        setPageNumber(1)
                    }}
                    className="rounded-lg border border-slate-300 px-3 py-1.5 text-sm"
                >
                    <option value="">{t('invitations.list.all')}</option>
                    {INVITATION_STATUSES.map(value => (
                        <option key={value} value={value}>{t(`status.${value.toLowerCase()}`)}</option>
                    ))}
                </select>
            </div>

            {isLoading && (
                <div className="space-y-2" aria-busy="true" aria-label={t('common.loading')}>
                    {[0, 1, 2].map(index => <div key={index} className="h-12 animate-pulse rounded-lg bg-slate-100" />)}
                </div>
            )}

            {isError && (
                <div className="rounded-lg border border-red-200 bg-red-50 p-4 text-sm text-red-700">
                    {t('invitations.list.loadError')}
                    <button type="button" onClick={() => refetch()} className="ml-3 font-medium underline">
                        {t('common.retry')}
                    </button>
                </div>
            )}

            {data && items.length === 0 && (
                <p className="rounded-lg border border-dashed border-slate-300 p-6 text-center text-sm text-slate-500">
                    {status ? t('invitations.list.emptyFiltered') : t('invitations.list.empty')}
                </p>
            )}

            {items.length > 0 && (
                <div className="overflow-x-auto rounded-xl border border-slate-200">
                    <table className="min-w-full divide-y divide-slate-200 text-sm">
                        <thead className="bg-slate-50 text-left text-xs font-medium tracking-wide text-slate-500 uppercase">
                            <tr>
                                <th scope="col" className="px-4 py-3">{t('invitations.list.recipient')}</th>
                                <th scope="col" className="px-4 py-3">{t('invitations.list.status')}</th>
                                <th scope="col" className="px-4 py-3">{t('invitations.list.sent')}</th>
                                <th scope="col" className="px-4 py-3">{t('invitations.list.responded')}</th>
                                <th scope="col" className="px-4 py-3"><span className="sr-only">{t('invitations.list.actions')}</span></th>
                            </tr>
                        </thead>
                        <tbody className="divide-y divide-slate-100 bg-white">
                            {items.map(item => (
                                <tr key={item.invitationId}>
                                    <td className="px-4 py-3">
                                        <span className="font-medium break-all text-slate-900">{recipient(item)}</span>
                                        <span className="block text-xs text-slate-500">
                                            {t(`invitations.list.kind.${item.recipientKind}`)}
                                        </span>
                                    </td>
                                    <td className="px-4 py-3"><StatusBadge status={item.status} /></td>
                                    <td className="px-4 py-3 text-slate-600">{formatDate(item.createdAt, i18n.language)}</td>
                                    <td className="px-4 py-3 text-slate-600">
                                        {item.respondedAt ? formatDate(item.respondedAt, i18n.language) : '—'}
                                    </td>
                                    <td className="px-4 py-3 text-right">
                                        {item.status === 'Pending' && (
                                            <button
                                                type="button"
                                                onClick={() => {
                                                    revoke.reset()
                                                    setRevoking(item)
                                                }}
                                                className="rounded-lg border border-red-200 px-3 py-1.5 text-xs font-medium text-red-600 hover:bg-red-50"
                                            >
                                                {t('invitations.revoke.action')}
                                                <span className="sr-only">: {recipient(item)}</span>
                                            </button>
                                        )}
                                    </td>
                                </tr>
                            ))}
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

            {inviting && <InviteDialog courseId={courseId} onClose={() => setInviting(false)} />}

            {revoking && (
                <ConfirmDialog
                    open
                    destructive
                    title={t('invitations.revoke.title')}
                    message={t('invitations.revoke.message', { recipient: recipient(revoking) })}
                    confirmLabel={t('invitations.revoke.action')}
                    pending={revoke.isPending}
                    error={revoke.isError ? t(getProblemMessageKey('revokeInvitation', revoke.error)) : null}
                    onCancel={closeRevoke}
                    onConfirm={() => revoke.mutate(revoking.invitationId, {
                        onSuccess: () => {
                            showToast(t('invitations.revoke.done'))
                            closeRevoke()
                        },
                    })}
                />
            )}
        </div>
    )
}
