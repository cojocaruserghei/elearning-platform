import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'

export type ClassroomStatusKind =
    | 'loading'
    | 'connecting'
    | 'reconnecting'
    | 'lost'
    | 'ended'
    | 'removed'
    | 'otherTab'
    | 'noAccess'
    | 'notFound'

interface ClassroomStatusProps {
    kind: ClassroomStatusKind
    /** Where "Back to course" goes; the course list when unknown. */
    courseId?: string | null
    onRetry?: () => void
    onUseThisTab?: () => void
}

const MESSAGE_KEYS: Record<ClassroomStatusKind, string> = {
    loading: 'common.loading',
    connecting: 'classroom.states.connecting',
    reconnecting: 'classroom.states.reconnecting',
    lost: 'classroom.states.lost',
    ended: 'classroom.states.ended',
    removed: 'classroom.states.removed',
    otherTab: 'classroom.states.otherTab',
    noAccess: 'classroom.states.noAccess',
    notFound: 'classroom.states.notFound',
}

const BUTTON = 'rounded-lg px-4 py-2 text-sm font-medium'

/** The classroom's full-page states (017 contracts/classroom-ui.md "States"). */
export function ClassroomStatus({ kind, courseId, onRetry, onUseThisTab }: ClassroomStatusProps) {
    const { t } = useTranslation()
    const busy = kind === 'loading' || kind === 'connecting' || kind === 'reconnecting'
    let actions: ReactNode = null

    const back = (
        <Link
            to={courseId ? `/courses/${courseId}` : '/courses'}
            className={`${BUTTON} border border-slate-300 bg-white text-slate-700 hover:bg-slate-50`}
        >
            {t('classroom.states.backToCourse')}
        </Link>
    )

    if (kind === 'lost' && onRetry) {
        actions = (
            <>
                <button type="button" onClick={onRetry} className={`${BUTTON} bg-blue-600 text-white hover:bg-blue-700`}>
                    {t('common.retry')}
                </button>
                {back}
            </>
        )
    } else if (kind === 'otherTab' && onUseThisTab) {
        actions = (
            <>
                <button type="button" onClick={onUseThisTab} className={`${BUTTON} bg-blue-600 text-white hover:bg-blue-700`}>
                    {t('classroom.states.useThisTab')}
                </button>
                {back}
            </>
        )
    } else if (!busy) {
        actions = back
    }

    return (
        <div className="rounded-xl border border-slate-200 bg-white p-8 text-center" role={busy ? 'status' : 'alert'}>
            <p className="text-slate-700">{t(MESSAGE_KEYS[kind])}</p>
            {actions && <div className="mt-4 flex justify-center gap-2">{actions}</div>}
        </div>
    )
}
