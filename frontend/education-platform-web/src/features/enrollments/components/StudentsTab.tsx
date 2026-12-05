import { useState } from 'react'
import { useTranslation } from 'react-i18next'

import { ConfirmDialog } from '../../../components/ui/ConfirmDialog'
import { StatusBadge } from '../../../components/ui/StatusBadge'
import { useToast } from '../../../components/ui/Toast'
import { formatDate } from '../../../lib/date-time'
import { getProblemMessageKey } from '../../../lib/problem-messages'
import type { CourseStatus } from '../../courses/types'
import { useCourseRoster } from '../hooks/use-course-roster'
import { useRosterCommand, type RosterCommand } from '../hooks/use-roster-mutations'
import { rosterDisplayStatus, type RosterEntry } from '../types'

function initials(name: string): string {
    return name
        .split(/\s+/)
        .filter(Boolean)
        .slice(0, 2)
        .map(part => part[0]!.toUpperCase())
        .join('')
}

interface StudentsTabProps {
    courseId: string
    courseStatus: CourseStatus
}

/**
 * The roster with Remove and Lift block (007 US5, data-model.md "Roster actions"). The email column
 * appears only when the API sends emails, which it does for Admins.
 */
export function StudentsTab({ courseId, courseStatus }: StudentsTabProps) {
    const { t, i18n } = useTranslation()
    const { showToast } = useToast()
    const [pageNumber, setPageNumber] = useState(1)
    const { data, isLoading, isError, refetch } = useCourseRoster(courseId, pageNumber)
    const command = useRosterCommand(courseId)
    const [pending, setPending] = useState<(RosterCommand & { name: string }) | null>(null)

    const entries = data?.items ?? []
    const showEmail = entries.some(entry => entry.email)
    const canAct = courseStatus !== 'Archived'

    const actionFor = (entry: RosterEntry): RosterCommand['kind'] | null => {
        if (!canAct) {
            return null
        }

        if (entry.status === 'Active') {
            return 'remove'
        }

        return entry.isBlocked ? 'liftBlock' : null
    }

    const close = () => {
        command.reset()
        setPending(null)
    }

    if (isLoading) {
        return (
            <div className="space-y-2" aria-busy="true" aria-label={t('common.loading')}>
                {[0, 1, 2].map(index => <div key={index} className="h-12 animate-pulse rounded-lg bg-slate-100" />)}
            </div>
        )
    }

    if (isError) {
        return (
            <div className="rounded-lg border border-red-200 bg-red-50 p-4 text-sm text-red-700">
                {t('roster.loadError')}
                <button type="button" onClick={() => refetch()} className="ml-3 font-medium underline">
                    {t('common.retry')}
                </button>
            </div>
        )
    }

    if (entries.length === 0) {
        return (
            <p className="rounded-lg border border-dashed border-slate-300 p-6 text-center text-sm text-slate-500">
                {t('roster.empty')}
            </p>
        )
    }

    return (
        <div className="space-y-4">
            <p className="text-sm text-slate-500">{t('roster.total', { count: data?.totalCount ?? 0 })}</p>

            <div className="overflow-x-auto rounded-xl border border-slate-200">
                <table className="min-w-full divide-y divide-slate-200 text-sm">
                    <thead className="bg-slate-50 text-left text-xs font-medium tracking-wide text-slate-500 uppercase">
                        <tr>
                            <th scope="col" className="px-4 py-3">{t('roster.columns.student')}</th>
                            {showEmail && <th scope="col" className="px-4 py-3">{t('roster.columns.email')}</th>}
                            <th scope="col" className="px-4 py-3">{t('roster.columns.status')}</th>
                            <th scope="col" className="px-4 py-3">{t('roster.columns.enrolled')}</th>
                            <th scope="col" className="px-4 py-3"><span className="sr-only">{t('roster.columns.actions')}</span></th>
                        </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-100 bg-white">
                        {entries.map(entry => {
                            const action = actionFor(entry)

                            return (
                                <tr key={entry.studentId}>
                                    <td className="px-4 py-3">
                                        <div className="flex items-center gap-3">
                                            <span aria-hidden="true" className="flex size-8 shrink-0 items-center justify-center rounded-full bg-blue-100 text-xs font-semibold text-blue-800">
                                                {initials(entry.displayName)}
                                            </span>
                                            <span className="font-medium text-slate-900">{entry.displayName}</span>
                                        </div>
                                    </td>
                                    {showEmail && <td className="px-4 py-3 text-slate-600">{entry.email}</td>}
                                    <td className="px-4 py-3"><StatusBadge status={rosterDisplayStatus(entry)} /></td>
                                    <td className="px-4 py-3 text-slate-600">
                                        {formatDate(entry.enrolledAt, i18n.language)}
                                        {entry.withdrawnAt && (
                                            <span className="block text-xs text-slate-400">
                                                {t('roster.leftOn', { date: formatDate(entry.withdrawnAt, i18n.language) })}
                                            </span>
                                        )}
                                    </td>
                                    <td className="px-4 py-3 text-right">
                                        {action && (
                                            <button
                                                type="button"
                                                onClick={() => {
                                                    command.reset()
                                                    setPending({ kind: action, studentId: entry.studentId, name: entry.displayName })
                                                }}
                                                className={action === 'remove'
                                                    ? 'rounded-lg border border-red-200 px-3 py-1.5 text-xs font-medium text-red-600 hover:bg-red-50'
                                                    : 'rounded-lg border border-slate-300 px-3 py-1.5 text-xs font-medium text-slate-700 hover:bg-slate-50'}
                                            >
                                                {t(`roster.actions.${action}`)}
                                                <span className="sr-only">: {entry.displayName}</span>
                                            </button>
                                        )}
                                    </td>
                                </tr>
                            )
                        })}
                    </tbody>
                </table>
            </div>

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
                    message={t(`roster.confirm.${pending.kind}Message`, { name: pending.name })}
                    confirmLabel={t(`roster.actions.${pending.kind}`)}
                    pending={command.isPending}
                    error={command.isError
                        ? t(getProblemMessageKey(pending.kind === 'remove' ? 'removeStudent' : 'liftBlock', command.error))
                        : null}
                    onCancel={close}
                    onConfirm={() => command.mutate(pending, {
                        onSuccess: () => {
                            showToast(t(`roster.done.${pending.kind}`, { name: pending.name }))
                            close()
                        },
                    })}
                />
            )}
        </div>
    )
}
