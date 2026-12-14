import { ChevronDown, ChevronUp, Plus } from 'lucide-react'
import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useSearchParams } from 'react-router-dom'

import { ConfirmDialog } from '../../../components/ui/ConfirmDialog'
import { MarkdownContent } from '../../../components/ui/MarkdownContent'
import { useToast } from '../../../components/ui/Toast'
import { getContentProblemKey } from '../../../lib/problem-messages'
import { showLinked } from '../../../lib/show-linked'
import type { CourseStatus } from '../../courses/types'
import { useFaq } from '../hooks/use-faq'
import { useAddFaqItem, useDeleteFaqItem, useReorderFaq, useUpdateFaqItem } from '../hooks/use-faq-mutations'
import { FAQ_LIMITS, type FaqItem } from '../types'
import { FaqItemForm } from './FaqItemForm'

interface FaqTabProps {
    courseId: string
    courseStatus: CourseStatus
}

type Editing = { mode: 'add' } | { mode: 'edit'; item: FaqItem } | null

/**
 * The owner's and Admin's FAQ tab (012 US4; contracts/course-content-ui.md, FAQ staff). `?item=` scrolls to
 * that entry and marks it (029).
 */
export function FaqTab({ courseId, courseStatus }: FaqTabProps) {
    const { t } = useTranslation()
    const { showToast } = useToast()
    const [searchParams] = useSearchParams()
    const linkedId = searchParams.get('item')
    const { data, isLoading, isError, refetch } = useFaq(courseId)
    const add = useAddFaqItem(courseId)
    const update = useUpdateFaqItem(courseId)
    const remove = useDeleteFaqItem(courseId)
    const reorder = useReorderFaq(courseId)
    const [editing, setEditing] = useState<Editing>(null)
    const [pendingDelete, setPendingDelete] = useState<FaqItem | null>(null)
    const archived = courseStatus === 'Archived'
    const problem = (error: unknown) => t(getContentProblemKey(error, 'faq'), { limit: FAQ_LIMITS.items })

    if (isLoading) {
        return (
            <div className="space-y-2" aria-busy="true" aria-label={t('common.loading')}>
                {[0, 1, 2].map(index => <div key={index} className="h-12 animate-pulse rounded-lg bg-slate-100" />)}
            </div>
        )
    }

    if (isError || !data) {
        return (
            <div className="rounded-lg border border-red-200 bg-red-50 p-4 text-sm text-red-700">
                {t('faq.loadError')}
                <button type="button" onClick={() => refetch()} className="ml-3 font-medium underline">
                    {t('common.retry')}
                </button>
            </div>
        )
    }

    const items = data.items
    const full = items.length >= FAQ_LIMITS.items

    const closeForm = () => {
        add.reset()
        update.reset()
        setEditing(null)
    }

    const closeDelete = () => {
        remove.reset()
        setPendingDelete(null)
    }

    const move = (index: number, offset: -1 | 1) => {
        const ids = items.map(item => item.id)
        const target = index + offset
        ;[ids[index], ids[target]] = [ids[target], ids[index]]

        reorder.mutate(ids, {
            onError: error => {
                const key = getContentProblemKey(error, 'faq')
                showToast(t(key.startsWith('faq.') ? key : 'faq.moveError', { limit: FAQ_LIMITS.items }))
            },
        })
    }

    return (
        <div className="space-y-4">
            {archived && (
                <p className="rounded-lg border border-slate-200 bg-slate-50 p-3 text-sm text-slate-600">
                    {t('faq.archivedNotice')}
                </p>
            )}

            {!archived && editing?.mode !== 'add' && (
                <div className="flex flex-wrap items-center gap-3">
                    <button
                        type="button"
                        onClick={() => {
                            closeForm()
                            setEditing({ mode: 'add' })
                        }}
                        disabled={full}
                        aria-describedby={full ? 'faq-limit-hint' : undefined}
                        className="inline-flex items-center gap-1.5 rounded-lg bg-blue-600 px-4 py-2 text-sm font-medium text-white hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50"
                    >
                        <Plus className="h-4 w-4" aria-hidden="true" />
                        {t('faq.add')}
                    </button>
                    {full && (
                        <p id="faq-limit-hint" className="text-sm text-slate-500">
                            {t('faq.limitHint', { limit: FAQ_LIMITS.items })}
                        </p>
                    )}
                </div>
            )}

            {editing?.mode === 'add' && (
                <FaqItemForm
                    title={t('faq.form.add')}
                    pending={add.isPending}
                    error={add.isError ? problem(add.error) : null}
                    onCancel={closeForm}
                    onSubmit={input => add.mutate(input, {
                        onSuccess: () => {
                            showToast(t('faq.added'))
                            closeForm()
                        },
                    })}
                />
            )}

            {items.length === 0
                ? (
                    <p className="rounded-lg border border-dashed border-slate-300 p-6 text-center text-sm text-slate-500">
                        {t('faq.empty')}
                    </p>
                )
                : (
                    <ol className="divide-y divide-slate-100 rounded-xl border border-slate-200 bg-white">
                        {items.map((item, index) => (
                            <li
                                key={item.id}
                                ref={item.id === linkedId ? showLinked : undefined}
                                tabIndex={item.id === linkedId ? -1 : undefined}
                                className={`p-4 ${item.id === linkedId ? 'bg-amber-50' : ''}`}
                            >
                                {editing?.mode === 'edit' && editing.item.id === item.id
                                    ? (
                                        <FaqItemForm
                                            title={t('faq.form.edit')}
                                            initial={{ question: item.question, answer: item.answer }}
                                            pending={update.isPending}
                                            error={update.isError ? problem(update.error) : null}
                                            onCancel={closeForm}
                                            onSubmit={input => update.mutate({ itemId: item.id, input }, {
                                                onSuccess: () => {
                                                    showToast(t('faq.saved'))
                                                    closeForm()
                                                },
                                            })}
                                        />
                                    )
                                    : (
                                        <div className="flex flex-col gap-3 sm:flex-row sm:items-start">
                                            <div className="min-w-0 flex-1">
                                                <p className="font-medium break-words text-slate-900">{item.question}</p>
                                                <MarkdownContent className="mt-1">{item.answer}</MarkdownContent>
                                            </div>

                                            {!archived && (
                                                <div className="flex shrink-0 items-center gap-1">
                                                    {index > 0 && (
                                                        <button
                                                            type="button"
                                                            onClick={() => move(index, -1)}
                                                            disabled={reorder.isPending}
                                                            aria-label={t('faq.moveUp', { question: item.question })}
                                                            title={t('faq.moveUp', { question: item.question })}
                                                            className="rounded-md p-1.5 text-slate-500 hover:bg-slate-100 hover:text-slate-900 disabled:opacity-50"
                                                        >
                                                            <ChevronUp className="h-4 w-4" aria-hidden="true" />
                                                        </button>
                                                    )}
                                                    {index < items.length - 1 && (
                                                        <button
                                                            type="button"
                                                            onClick={() => move(index, 1)}
                                                            disabled={reorder.isPending}
                                                            aria-label={t('faq.moveDown', { question: item.question })}
                                                            title={t('faq.moveDown', { question: item.question })}
                                                            className="rounded-md p-1.5 text-slate-500 hover:bg-slate-100 hover:text-slate-900 disabled:opacity-50"
                                                        >
                                                            <ChevronDown className="h-4 w-4" aria-hidden="true" />
                                                        </button>
                                                    )}
                                                    <button
                                                        type="button"
                                                        onClick={() => {
                                                            closeForm()
                                                            setEditing({ mode: 'edit', item })
                                                        }}
                                                        aria-label={t('faq.editLabel', { question: item.question })}
                                                        className="rounded-lg px-3 py-1.5 text-sm font-medium text-slate-700 hover:bg-slate-100"
                                                    >
                                                        {t('faq.edit')}
                                                    </button>
                                                    <button
                                                        type="button"
                                                        onClick={() => {
                                                            remove.reset()
                                                            setPendingDelete(item)
                                                        }}
                                                        aria-label={t('faq.deleteLabel', { question: item.question })}
                                                        className="rounded-lg px-3 py-1.5 text-sm font-medium text-red-600 hover:bg-red-50"
                                                    >
                                                        {t('faq.delete')}
                                                    </button>
                                                </div>
                                            )}
                                        </div>
                                    )}
                            </li>
                        ))}
                    </ol>
                )}

            {pendingDelete && (
                <ConfirmDialog
                    open
                    destructive
                    title={t('faq.confirmDelete.title')}
                    message={t('faq.confirmDelete.message', { question: pendingDelete.question })}
                    confirmLabel={t('faq.delete')}
                    pending={remove.isPending}
                    error={remove.isError ? problem(remove.error) : null}
                    onCancel={closeDelete}
                    onConfirm={() => remove.mutate(pendingDelete.id, {
                        onSuccess: () => {
                            showToast(t('faq.deleted'))
                            closeDelete()
                        },
                    })}
                />
            )}
        </div>
    )
}
