import { useTranslation } from 'react-i18next'

import type { QuestionStatus } from '../types'

const styles: Record<QuestionStatus, string> = {
    Waiting: 'bg-amber-50 text-amber-800 ring-amber-200',
    Answered: 'bg-emerald-50 text-emerald-800 ring-emerald-200',
    Resolved: 'bg-slate-100 text-slate-700 ring-slate-200',
}

export function QuestionStatusBadge({ status }: { status: QuestionStatus }) {
    const { t } = useTranslation()

    return (
        <span className={`inline-flex shrink-0 items-center rounded-full px-2.5 py-0.5 text-xs font-medium ring-1 ring-inset ${styles[status]}`}>
            {t(`questions.status.${status.toLowerCase()}`)}
        </span>
    )
}
