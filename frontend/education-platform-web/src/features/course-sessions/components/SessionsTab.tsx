import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { CalendarPlus } from 'lucide-react'

import { ConfirmDialog } from '../../../components/ui/ConfirmDialog'
import { MarkdownContent } from '../../../components/ui/MarkdownContent'
import { StatusBadge } from '../../../components/ui/StatusBadge'
import { useToast } from '../../../components/ui/Toast'
import { formatSessionTime, formatTimeOfDay } from '../../../lib/date-time'
import { getProblemMessageKey, type ProblemAction } from '../../../lib/problem-messages'
import type { CourseStatus } from '../../courses/types'
import { useCourseSessions } from '../hooks/use-course-sessions'
import { useSessionCommand } from '../hooks/use-course-session-mutations'
import { getSessionActions, type SessionAction } from '../session-actions'
import type { CourseSession } from '../types'
import { SessionChangeDialog } from './SessionChangeDialog'
import { SessionClassroomLink } from './SessionClassroomLink'
import { SessionForm } from './SessionForm'

const problemActions: Record<SessionAction | 'plan', ProblemAction> = {
    plan: 'planSession',
    edit: 'updateSession',
    reschedule: 'rescheduleSession',
    cancel: 'cancelSession',
    start: 'startSession',
    complete: 'completeSession',
}

type OpenAction =
    | { kind: 'plan' }
    | { kind: SessionAction; session: CourseSession }

interface SessionsTabProps {
    courseId: string
    courseStatus: CourseStatus
    onDirtyChange: (dirty: boolean) => void
}

/** Plan, edit, reschedule, cancel, start and complete sessions (007 US4). */
export function SessionsTab({ courseId, courseStatus, onDirtyChange }: SessionsTabProps) {
    const { t, i18n } = useTranslation()
    const { showToast } = useToast()
    const { data: sessions, isLoading, isError, refetch } = useCourseSessions(courseId)
    const command = useSessionCommand(courseId)
    const [open, setOpen] = useState<OpenAction | null>(null)
    const canPlan = courseStatus !== 'Archived'
    const now = new Date()

    const close = () => {
        command.reset()
        setOpen(null)
        onDirtyChange(false)
    }

    const errorText = open && command.isError
        ? t(getProblemMessageKey(problemActions[open.kind], command.error))
        : null

    const done = (key: string) => ({
        onSuccess: () => {
            showToast(t(key))
            close()
        },
    })

    const actionButton = (session: CourseSession, action: SessionAction) => (
        <button
            key={action}
            type="button"
            onClick={() => {
                command.reset()
                setOpen({ kind: action, session })
            }}
            className={action === 'start'
                ? 'rounded-lg bg-blue-600 px-3 py-1.5 text-xs font-medium text-white hover:bg-blue-700'
                : action === 'cancel'
                    ? 'rounded-lg border border-red-200 px-3 py-1.5 text-xs font-medium text-red-600 hover:bg-red-50'
                    : 'rounded-lg border border-slate-300 px-3 py-1.5 text-xs font-medium text-slate-700 hover:bg-slate-50'}
        >
            {t(`sessions.actions.${action}`)}
            <span className="sr-only">: {session.title}</span>
        </button>
    )

    return (
        <div className="space-y-5">
            {canPlan && open?.kind !== 'plan' && (
                <button
                    type="button"
                    onClick={() => {
                        command.reset()
                        setOpen({ kind: 'plan' })
                    }}
                    className="inline-flex items-center gap-2 rounded-lg bg-blue-600 px-4 py-2 text-sm font-medium text-white hover:bg-blue-700"
                >
                    <CalendarPlus aria-hidden="true" className="size-4" />
                    {t('sessions.plan')}
                </button>
            )}

            {open?.kind === 'plan' && (
                <SessionForm
                    mode="plan"
                    pending={command.isPending}
                    serverError={errorText}
                    onDirtyChange={onDirtyChange}
                    onCancel={close}
                    onSubmit={request => command.mutate({ kind: 'plan', request }, done('sessions.done.plan'))}
                />
            )}

            {isLoading && (
                <div className="space-y-3" aria-busy="true" aria-label={t('common.loading')}>
                    {[0, 1].map(index => <div key={index} className="h-20 animate-pulse rounded-lg bg-slate-100" />)}
                </div>
            )}

            {isError && (
                <div className="rounded-lg border border-red-200 bg-red-50 p-4 text-sm text-red-700">
                    {t('sessions.loadError')}
                    <button type="button" onClick={() => refetch()} className="ml-3 font-medium underline">
                        {t('common.retry')}
                    </button>
                </div>
            )}

            {sessions && sessions.length === 0 && (
                <p className="rounded-lg border border-dashed border-slate-300 p-6 text-center text-sm text-slate-500">
                    {t('sessions.empty')}
                </p>
            )}

            {sessions && sessions.length > 0 && (
                <ul className="divide-y divide-slate-100 rounded-xl border border-slate-200">
                    {sessions.map(session => {
                        const actions = getSessionActions(session, courseStatus, now)
                        const editing = open?.kind === 'edit' && open.session.id === session.id

                        return (
                            <li key={session.id} className="space-y-3 p-4">
                                <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
                                    <div className="min-w-0 space-y-1">
                                        <div className="flex flex-wrap items-center gap-2">
                                            <h4 className="font-medium text-slate-900">{session.title}</h4>
                                            <StatusBadge status={session.status} />
                                        </div>
                                        <p className="text-sm text-slate-600">
                                            {formatSessionTime(session.startsAt, i18n.language)}
                                            {' – '}
                                            {formatTimeOfDay(session.endsAt, i18n.language)}
                                        </p>
                                    </div>

                                    {!editing && (actions.length > 0 || session.classroomId) && (
                                        <div className="flex flex-wrap gap-2">
                                            <SessionClassroomLink session={session} />
                                            {actions.map(action => actionButton(session, action))}
                                        </div>
                                    )}
                                </div>

                                {session.description && !editing && (
                                    <MarkdownContent className="text-slate-600">{session.description}</MarkdownContent>
                                )}

                                {editing && (
                                    <SessionForm
                                        mode="edit"
                                        initialTitle={session.title}
                                        initialDescription={session.description ?? ''}
                                        pending={command.isPending}
                                        serverError={errorText}
                                        onDirtyChange={onDirtyChange}
                                        onCancel={close}
                                        onSubmit={request => command.mutate(
                                            {
                                                kind: 'edit',
                                                sessionId: session.id,
                                                request: { title: request.title, description: request.description },
                                            },
                                            done('sessions.done.edit'),
                                        )}
                                    />
                                )}
                            </li>
                        )
                    })}
                </ul>
            )}

            {(open?.kind === 'reschedule' || open?.kind === 'cancel') && (
                <SessionChangeDialog
                    kind={open.kind}
                    session={open.session}
                    pending={command.isPending}
                    error={errorText}
                    onCancel={close}
                    onConfirm={change => command.mutate(
                        open.kind === 'reschedule'
                            ? {
                                kind: 'reschedule',
                                sessionId: open.session.id,
                                request: { reason: change.reason, startsAt: change.startsAt!, endsAt: change.endsAt! },
                            }
                            : { kind: 'cancel', sessionId: open.session.id, reason: change.reason },
                        done(`sessions.done.${open.kind}`),
                    )}
                />
            )}

            {(open?.kind === 'start' || open?.kind === 'complete') && (
                <ConfirmDialog
                    open
                    title={t(`sessions.${open.kind}.title`)}
                    message={t(`sessions.${open.kind}.message`, { title: open.session.title })}
                    confirmLabel={t(`sessions.actions.${open.kind}`)}
                    pending={command.isPending}
                    error={errorText}
                    onCancel={close}
                    onConfirm={() => command.mutate(
                        { kind: open.kind as 'start' | 'complete', sessionId: open.session.id },
                        done(`sessions.done.${open.kind}`),
                    )}
                />
            )}
        </div>
    )
}
