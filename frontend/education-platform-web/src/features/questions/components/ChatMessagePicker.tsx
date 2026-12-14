import { useQuery } from '@tanstack/react-query'
import { useId, useState } from 'react'
import { useTranslation } from 'react-i18next'

import { formatDateTime } from '../../../lib/date-time'
import { classroomApi, classroomQueryKeys } from '../../classroom/api/classroom-api'

const PAGE_SIZE = 20

interface ChatMessagePickerProps {
    classroomId: string
    value: string | null
    /** The message that says what is wrong with the choice, when something is. */
    errorId?: string
    onChange: (messageId: string) => void
}

/** The messages of one chat, oldest first, a page at a time, to choose one from (029 US3). */
export function ChatMessagePicker({ classroomId, value, errorId, onChange }: ChatMessagePickerProps) {
    const { t, i18n } = useTranslation()
    const name = useId()
    const [pageNumber, setPageNumber] = useState(1)
    const { data, isError, refetch } = useQuery({
        queryKey: [...classroomQueryKeys.detail(classroomId), 'messages', { pageNumber, pageSize: PAGE_SIZE }],
        queryFn: () => classroomApi.getClassroomMessages(classroomId, pageNumber, PAGE_SIZE),
        retry: false,
        placeholderData: previous => previous,
    })
    // Kept to show the choice on every page.
    const [chosen, setChosen] = useState<string | null>(null)

    if (isError) {
        return (
            <p role="alert" className="text-sm text-red-700">
                {t('questions.source.loadError')}
                <button type="button" onClick={() => refetch()} className="ml-2 font-medium underline">{t('common.retry')}</button>
            </p>
        )
    }

    if (!data) {
        return <div className="h-24 animate-pulse rounded-lg bg-slate-100" aria-busy="true" aria-label={t('common.loading')} />
    }

    return (
        <div className="space-y-2">
            <p id={`${name}-label`} className="text-sm font-medium text-slate-700">{t('questions.source.message')}</p>
            <div
                // Another page starts at its top.
                key={data.pageNumber}
                role="radiogroup"
                tabIndex={-1}
                aria-labelledby={`${name}-label`}
                aria-invalid={errorId !== undefined}
                aria-describedby={errorId}
                className="max-h-64 divide-y divide-slate-100 overflow-y-auto rounded-lg border border-slate-300 bg-white aria-invalid:border-red-400"
            >
                {data.items.map(message => {
                    const text = message.content || message.sharedMaterial?.fileName

                    // Only a shared document that is gone: nothing is left to ask about.
                    return text && (
                        <label key={message.id} className="flex cursor-pointer gap-3 px-3 py-2 text-sm hover:bg-slate-50">
                            <input
                                type="radio"
                                name={name}
                                value={message.id}
                                checked={message.id === value}
                                onChange={() => {
                                    setChosen(`${message.senderDisplayName}: ${text}`)
                                    onChange(message.id)
                                }}
                                className="mt-1 shrink-0"
                            />
                            <span className="min-w-0">
                                <span className="font-medium text-slate-900">{message.senderDisplayName}</span>
                                <time dateTime={message.sentAt} className="ml-2 text-xs text-slate-500">
                                    {formatDateTime(message.sentAt, i18n.language)}
                                </time>
                                <span className="line-clamp-3 break-words text-slate-700">{text}</span>
                            </span>
                        </label>
                    )
                })}
            </div>

            {data.totalPages > 1 && (
                <nav aria-label={t('classroom.chatPage.pages')} className="flex items-center justify-between text-sm">
                    <button
                        type="button"
                        disabled={pageNumber <= 1}
                        onClick={() => setPageNumber(pageNumber - 1)}
                        className="rounded-lg border border-slate-300 bg-white px-3 py-1.5 disabled:opacity-40"
                    >
                        {t('classroom.chatPage.earlier')}
                    </button>
                    <span>{t('classroom.stage.page', { page: pageNumber, total: data.totalPages })}</span>
                    <button
                        type="button"
                        disabled={pageNumber >= data.totalPages}
                        onClick={() => setPageNumber(pageNumber + 1)}
                        className="rounded-lg border border-slate-300 bg-white px-3 py-1.5 disabled:opacity-40"
                    >
                        {t('classroom.chatPage.later')}
                    </button>
                </nav>
            )}

            {value && chosen && (
                <p className="line-clamp-2 text-xs break-words text-slate-600">{t('questions.source.chosen', { message: chosen })}</p>
            )}
        </div>
    )
}
