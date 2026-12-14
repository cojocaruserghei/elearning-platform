import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useLocation } from 'react-router-dom'

import { formatDateTime } from '../../../lib/date-time'
import { useQuestions } from '../hooks/use-questions'
import type { QuestionRole, QuestionStatus } from '../types'
import { QuestionSourceLabel } from './QuestionSourceLink'
import { QuestionStatusBadge } from './QuestionStatusBadge'

interface QuestionListProps {
    courseId: string
    role: QuestionRole
    /** Only these; null shows all. Give the list a `key` with it, so it starts again at page 1. */
    status?: QuestionStatus | null
}

/** The questions in the API's order, each opening its conversation (contracts/questions-ui.md). */
export function QuestionList({ courseId, role, status = null }: QuestionListProps) {
    const { t, i18n } = useTranslation()
    const { search } = useLocation()
    const [pageNumber, setPageNumber] = useState(1)
    const { data, isLoading, isError, refetch } = useQuestions(courseId, { pageNumber, status })

    if (isLoading) {
        return (
            <div className="space-y-2" aria-busy="true" aria-label={t('common.loading')}>
                {[0, 1, 2].map(index => <div key={index} className="h-16 animate-pulse rounded-lg bg-slate-100" />)}
            </div>
        )
    }

    if (isError || !data) {
        return (
            <div role="alert" className="rounded-lg border border-red-200 bg-red-50 p-4 text-sm text-red-700">
                {t('questions.loadError')}
                <button type="button" onClick={() => refetch()} className="ml-3 font-medium underline">
                    {t('common.retry')}
                </button>
            </div>
        )
    }

    const linkTo = (questionId: string) => {
        const params = new URLSearchParams(search)
        params.set('question', questionId)
        return { search: `?${params}` }
    }

    return (
        <div className="space-y-4">
            {data.items.length === 0
                ? (
                    <p className="rounded-lg border border-dashed border-slate-300 p-6 text-center text-sm text-slate-500">
                        {t(`questions.empty.${status?.toLowerCase() ?? role}`)}
                    </p>
                )
                : (
                    <ul aria-label={t('questions.heading')} className="divide-y divide-slate-100 rounded-xl border border-slate-200 bg-white">
                        {data.items.map(question => (
                            <li key={question.id}>
                                <Link
                                    to={linkTo(question.id)}
                                    className="block space-y-1 px-4 py-3 hover:bg-slate-50 focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-blue-500"
                                >
                                    {question.student && (
                                        <span className="flex flex-wrap items-center gap-x-2 text-sm">
                                            <span className="font-medium text-slate-900">
                                                {question.student.displayName ?? t('questions.aStudent')}
                                            </span>
                                            {!question.student.isEnrolled && (
                                                <span className="text-xs text-slate-500">{t('questions.noLongerEnrolled')}</span>
                                            )}
                                        </span>
                                    )}
                                    <span className="line-clamp-2 text-sm break-words text-slate-700">{question.text}</span>
                                    {question.source && (
                                        // Not a link: the row is one already.
                                        <span className="flex items-start gap-1.5 text-xs text-slate-500">
                                            <QuestionSourceLabel source={question.source} />
                                        </span>
                                    )}
                                    <span className="flex flex-wrap items-center gap-3 text-xs text-slate-500">
                                        <QuestionStatusBadge status={question.status} />
                                        <time dateTime={question.lastMessageAt}>
                                            {formatDateTime(question.lastMessageAt, i18n.language)}
                                        </time>
                                    </span>
                                </Link>
                            </li>
                        ))}
                    </ul>
                )}

            {(data.totalPages > 1 || pageNumber > 1) && (
                <div className="flex items-center justify-between">
                    <p className="text-sm text-slate-500">
                        {t('courses.pagination', { currentPage: data.pageNumber, totalPages: data.totalPages })}
                    </p>
                    <div className="flex gap-2">
                        <button
                            type="button"
                            disabled={pageNumber <= 1}
                            onClick={() => setPageNumber(page => page - 1)}
                            className="rounded-lg border border-slate-300 px-3 py-1.5 text-sm text-slate-700 hover:bg-slate-50 disabled:opacity-50"
                        >
                            {t('common.previous')}
                        </button>
                        <button
                            type="button"
                            disabled={pageNumber >= data.totalPages}
                            onClick={() => setPageNumber(page => page + 1)}
                            className="rounded-lg border border-slate-300 px-3 py-1.5 text-sm text-slate-700 hover:bg-slate-50 disabled:opacity-50"
                        >
                            {t('common.next')}
                        </button>
                    </div>
                </div>
            )}
        </div>
    )
}
