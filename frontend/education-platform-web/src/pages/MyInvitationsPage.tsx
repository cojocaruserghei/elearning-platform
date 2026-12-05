import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'
import { Mail, UserRound } from 'lucide-react'

import { ConfirmDialog } from '../components/ui/ConfirmDialog'
import { PageContainer } from '../components/ui/PageContainer'
import { PageHeader } from '../components/ui/PageHeader'
import { useToast } from '../components/ui/Toast'
import { formatDate } from '../lib/date-time'
import { getProblemMessageKey } from '../lib/problem-messages'
import { useDeclineInvitation } from '../features/invitations/hooks/use-invitation-mutations'
import { useMyInvitations } from '../features/invitations/hooks/use-my-invitations'
import type { MyInvitation } from '../features/invitations/types'

/** `/invitations`: the student's usable invitations, to open or decline (008 US3). */
export function MyInvitationsPage() {
    const { t, i18n } = useTranslation()
    const { showToast } = useToast()
    const { data: invitations, isLoading, isError, refetch } = useMyInvitations()
    const decline = useDeclineInvitation()
    const [declining, setDeclining] = useState<MyInvitation | null>(null)

    const closeDecline = () => {
        decline.reset()
        setDeclining(null)
    }

    return (
        <PageContainer>
            <PageHeader title={t('invitations.mine.title')} description={t('invitations.mine.description')} />

            {isLoading && (
                <div className="space-y-3" aria-busy="true" aria-label={t('common.loading')}>
                    {[0, 1].map(index => <div key={index} className="h-24 animate-pulse rounded-xl bg-slate-100" />)}
                </div>
            )}

            {isError && (
                <div className="rounded-xl border border-red-200 bg-red-50 p-6">
                    <p className="font-medium text-red-800">{t('invitations.mine.loadError')}</p>
                    <button
                        type="button"
                        onClick={() => refetch()}
                        className="mt-4 rounded-lg bg-red-700 px-4 py-2 text-sm font-medium text-white hover:bg-red-800"
                    >
                        {t('common.retry')}
                    </button>
                </div>
            )}

            {invitations && invitations.length === 0 && (
                <div className="rounded-xl border border-dashed border-slate-300 bg-white p-10 text-center">
                    <Mail aria-hidden="true" className="mx-auto size-7 text-slate-400" />
                    <p className="mt-3 text-sm font-medium text-slate-700">{t('invitations.mine.empty')}</p>
                    <p className="mt-1 text-xs text-slate-500">{t('invitations.mine.emptyDescription')}</p>
                </div>
            )}

            {invitations && invitations.length > 0 && (
                <ul className="space-y-3">
                    {invitations.map(invitation => (
                        <li
                            key={invitation.invitationId}
                            className="flex flex-col gap-4 rounded-xl border border-slate-200 bg-white p-5 sm:flex-row sm:items-center sm:justify-between"
                        >
                            <div className="min-w-0">
                                <h3 className="font-semibold break-words text-slate-900">{invitation.courseTitle}</h3>
                                <p className="mt-1 flex items-center gap-1.5 text-sm text-slate-600">
                                    <UserRound aria-hidden="true" className="size-4 text-slate-400" />
                                    {t('invitations.mine.from', { teacher: invitation.teacherDisplayName })}
                                </p>
                                <p className="mt-1 text-xs text-slate-500">
                                    {t('invitations.mine.sent', { date: formatDate(invitation.sentAt, i18n.language) })}
                                </p>
                            </div>

                            <div className="flex shrink-0 gap-2">
                                <Link
                                    to={`/catalog/${invitation.courseId}`}
                                    className="rounded-lg bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-700"
                                >
                                    {t('invitations.mine.viewCourse')}
                                </Link>
                                <button
                                    type="button"
                                    onClick={() => {
                                        decline.reset()
                                        setDeclining(invitation)
                                    }}
                                    className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
                                >
                                    {t('invitations.mine.decline')}
                                    <span className="sr-only">: {invitation.courseTitle}</span>
                                </button>
                            </div>
                        </li>
                    ))}
                </ul>
            )}

            {declining && (
                <ConfirmDialog
                    open
                    destructive
                    title={t('invitations.mine.declineTitle')}
                    message={t('invitations.mine.declineMessage', { course: declining.courseTitle })}
                    confirmLabel={t('invitations.mine.decline')}
                    pending={decline.isPending}
                    error={decline.isError ? t(getProblemMessageKey('declineInvitation', decline.error)) : null}
                    onCancel={closeDecline}
                    onConfirm={() => decline.mutate(declining.invitationId, {
                        onSuccess: () => {
                            showToast(t('invitations.mine.declined'))
                            closeDecline()
                        },
                    })}
                />
            )}
        </PageContainer>
    )
}
