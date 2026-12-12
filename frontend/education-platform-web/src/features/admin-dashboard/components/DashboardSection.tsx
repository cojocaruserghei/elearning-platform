import { CircleAlert, RotateCw } from 'lucide-react'
import { useId, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'

interface SectionQuery {
    isPending: boolean
    isError: boolean
    isFetching: boolean
    refetch: () => unknown
}

interface DashboardSectionProps {
    title: string
    /** Loads the section's data. Its state decides between the placeholder, the error and the content. */
    query: SectionQuery
    actions?: ReactNode
    /** Shown instead of the content when there is nothing to show. */
    emptyMessage?: string
    isEmpty?: boolean
    /** Without a card around it, for content that brings its own cards. */
    plain?: boolean
    className?: string
    children: ReactNode
}

/** One part of the dashboard with its own loading, error and empty state, so a failure stays local (028 FR-012). */
export function DashboardSection({
    title,
    query,
    actions,
    emptyMessage,
    isEmpty = false,
    plain = false,
    className = '',
    children,
}: DashboardSectionProps) {
    const { t } = useTranslation()
    const titleId = useId()

    const renderBody = () => {
        if (query.isPending) {
            return (
                <div role="status">
                    <span className="sr-only">{t('common.loading')}</span>
                    <div className="h-32 animate-pulse rounded-lg bg-slate-100" />
                </div>
            )
        }

        if (query.isError) {
            return (
                <div role="alert" className="flex flex-col items-center gap-3 rounded-lg bg-slate-50 p-8 text-center">
                    <CircleAlert size={24} aria-hidden="true" className="text-red-600" />
                    <p className="text-sm text-slate-700">{t('adminDashboard.loadError')}</p>
                    <button
                        type="button"
                        onClick={() => void query.refetch()}
                        disabled={query.isFetching}
                        className="inline-flex items-center gap-2 rounded-lg border border-slate-200 bg-white px-3 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:opacity-60"
                    >
                        <RotateCw size={16} aria-hidden="true" className={query.isFetching ? 'animate-spin' : ''} />
                        {t('common.retry')}
                    </button>
                </div>
            )
        }

        if (isEmpty) {
            return (
                <p className="rounded-lg border border-dashed border-slate-300 p-8 text-center text-sm text-slate-600">
                    {emptyMessage}
                </p>
            )
        }

        return children
    }

    return (
        <section
            aria-labelledby={titleId}
            className={`min-w-0 ${plain ? '' : 'rounded-xl border border-slate-200 bg-white p-6'} ${className}`}
        >
            <div className="mb-5 flex flex-wrap items-center justify-between gap-3">
                <h3 id={titleId} className="font-semibold text-slate-900">{title}</h3>
                {actions}
            </div>
            {renderBody()}
        </section>
    )
}
