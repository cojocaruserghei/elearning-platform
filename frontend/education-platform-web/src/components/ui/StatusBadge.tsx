import { useTranslation } from 'react-i18next'

type Status = 'Draft' | 'Published' | 'Archived' | 'Scheduled' | 'Live' | 'Completed' | 'Cancelled' |
    'Active' | 'Withdrawn' | 'Removed' | 'Pending' | 'Accepted' | 'Declined' | 'Revoked' | 'Expired'

const styles: Record<Status, string> = {
    Draft: 'bg-amber-50 text-amber-800 ring-amber-200',
    Published: 'bg-emerald-50 text-emerald-800 ring-emerald-200',
    Archived: 'bg-slate-100 text-slate-700 ring-slate-200',
    Scheduled: 'bg-blue-50 text-blue-800 ring-blue-200',
    Live: 'bg-red-50 text-red-700 ring-red-200',
    Completed: 'bg-slate-100 text-slate-700 ring-slate-200',
    Cancelled: 'bg-slate-100 text-slate-500 ring-slate-200',
    Active: 'bg-emerald-50 text-emerald-800 ring-emerald-200',
    Withdrawn: 'bg-slate-100 text-slate-700 ring-slate-200',
    Removed: 'bg-red-50 text-red-700 ring-red-200',
    Pending: 'bg-blue-50 text-blue-800 ring-blue-200',
    Accepted: 'bg-emerald-50 text-emerald-800 ring-emerald-200',
    Declined: 'bg-amber-50 text-amber-800 ring-amber-200',
    Revoked: 'bg-slate-100 text-slate-600 ring-slate-200',
    Expired: 'bg-slate-100 text-slate-500 ring-slate-200',
}

/** A translated status label for courses, sessions, enrollments and invitations. */
export function StatusBadge({ status }: { status: Status }) {
    const { t } = useTranslation()

    return (
        <span className={`inline-flex shrink-0 items-center rounded-full px-2.5 py-0.5 text-xs font-medium ring-1 ring-inset ${styles[status]}`}>
            {t(`status.${status.toLowerCase()}`)}
        </span>
    )
}
