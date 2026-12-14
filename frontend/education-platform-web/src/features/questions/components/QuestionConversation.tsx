import { useEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useSearchParams } from 'react-router-dom'

import { ConfirmDialog } from '../../../components/ui/ConfirmDialog'
import { useToast } from '../../../components/ui/Toast'
import { formatDateTime } from '../../../lib/date-time'
import { useCorrectReply, useDeleteQuestion, useResolveQuestion, useSendMessage } from '../hooks/use-question-mutations'
import type { useQuestionConversation } from '../hooks/use-questions'
import { getQuestionActions } from '../question-actions'
import { getQuestionErrorKey } from '../question-errors'
import { QUESTION_LIMITS, type QuestionCourse, type QuestionMessage, type QuestionRole } from '../types'
import { QuestionSourceLink } from './QuestionSourceLink'
import { QuestionStatusBadge } from './QuestionStatusBadge'
import { QuestionTextForm } from './QuestionTextForm'

interface QuestionConversationProps {
    course: QuestionCourse
    role: QuestionRole
    conversation: ReturnType<typeof useQuestionConversation>
}

/** Loads the conversation; `ConversationView` shows it. */
export function QuestionConversation({ course, role, conversation }: QuestionConversationProps) {
    const { t } = useTranslation()

    if (conversation.isPending) {
        return (
            <div className="space-y-2" aria-busy="true" aria-label={t('common.loading')}>
                {[0, 1].map(index => <div key={index} className="h-20 animate-pulse rounded-lg bg-slate-100" />)}
            </div>
        )
    }

    if (!conversation.data) {
        return (
            <div role="alert" className="rounded-lg border border-red-200 bg-red-50 p-4 text-sm text-red-700">
                {t('questions.conversation.loadError')}
                <button type="button" onClick={() => conversation.refetch()} className="ml-3 font-medium underline">
                    {t('common.retry')}
                </button>
            </div>
        )
    }

    return <ConversationView course={course} role={role} conversation={conversation} />
}

/** The messages, oldest first, the box to write in and "Mark as resolved" (contracts/questions-ui.md). */
function ConversationView({ course, role, conversation }: QuestionConversationProps) {
    const { t } = useTranslation()
    const list = useRef<HTMLOListElement>(null)

    const pages = conversation.data!.pages
    const question = pages[0]!.question
    const messages = pages.toReversed().flatMap(page => page.messages)
    const newest = messages.at(-1)!
    const actions = getQuestionActions(question, course.status, role)

    const nameOf = (message: QuestionMessage) =>
        message.authorName ?? t(message.isReply ? 'questions.teacher' : 'questions.aStudent')

    // Announced once it isn't the message the conversation opened with, so earlier ones never are.
    const [openedWith] = useState(newest.id)
    const announcement = newest.id === openedWith
        ? ''
        : t('questions.conversation.newMessage', { name: nameOf(newest), text: newest.text })

    const showEarlier = async () => {
        const { hasNextPage } = await conversation.fetchNextPage()
        if (!hasNextPage) {
            // The button is gone, and the focus would be too.
            list.current?.focus()
        }
    }

    return (
        <div className="space-y-4">
            <div className="flex flex-wrap items-center gap-3">
                <QuestionStatusBadge status={question.status} />
                {question.student && (
                    <p className="text-sm text-slate-600">
                        {question.student.displayName ?? t('questions.aStudent')}
                        {!question.student.isEnrolled && ` · ${t('questions.noLongerEnrolled')}`}
                    </p>
                )}
            </div>

            {question.source && <QuestionSourceLink courseId={course.id} source={question.source} />}

            {conversation.hasNextPage && (
                <div className="text-center">
                    <button
                        type="button"
                        onClick={() => void showEarlier()}
                        disabled={conversation.isFetchingNextPage}
                        className="rounded-lg border border-slate-300 px-3 py-1.5 text-sm text-slate-700 hover:bg-slate-50 disabled:opacity-50"
                    >
                        {t('questions.conversation.showEarlier')}
                    </button>
                    {conversation.isFetchNextPageError && (
                        <p role="alert" className="mt-2 text-sm text-red-600">{t('questions.conversation.loadError')}</p>
                    )}
                </div>
            )}

            <ol ref={list} tabIndex={-1} aria-label={t('questions.conversation.messages')} className="space-y-3 focus:outline-none">
                {messages.map(message => (
                    <Message
                        key={message.id}
                        message={message}
                        name={nameOf(message)}
                        correctIn={actions.correct && message.isReply && message.isMine ? { course, questionId: question.id } : null}
                    />
                ))}
            </ol>

            <p role="status" className="sr-only">{announcement}</p>

            <div className="flex flex-wrap items-start gap-3 empty:hidden">
                {actions.resolve && (
                    <ResolveButton
                        course={course}
                        role={role}
                        questionId={question.id}
                        lastMessageId={newest.id}
                        // The button is gone then, and the focus would be too.
                        onResolved={() => list.current?.focus()}
                    />
                )}
                {role === 'student' && (
                    <DeleteQuestion course={course} questionId={question.id} allowed={actions.remove} hasReply={question.hasReply} />
                )}
            </div>

            {question.status === 'Resolved' && actions.write && (
                <p className="text-sm text-slate-600">{t('questions.resolve.reopens')}</p>
            )}

            {actions.writingOff === null
                ? <MessageForm course={course} role={role} questionId={question.id} />
                : <p className="rounded-lg bg-slate-50 p-4 text-sm text-slate-600">{t(`questions.writingOff.${actions.writingOff}`)}</p>}
        </div>
    )
}

interface MessageProps {
    message: QuestionMessage
    name: string
    /** Set when the viewer may correct it. */
    correctIn: Pick<ActionProps, 'course' | 'questionId'> | null
}

function Message({ message, name, correctIn }: MessageProps) {
    const { t, i18n } = useTranslation()
    const [correcting, setCorrecting] = useState(false)
    const correctButton = useRef<HTMLButtonElement>(null)

    // The form held the focus and is gone.
    const wasCorrecting = useRef(false)
    useEffect(() => {
        if (wasCorrecting.current && !correcting) {
            correctButton.current?.focus()
        }
        wasCorrecting.current = correcting
    }, [correcting])

    if (correcting && correctIn) {
        return (
            <li className="rounded-xl border border-blue-200 bg-blue-50 p-4">
                <CorrectionForm {...correctIn} message={message} onClose={() => setCorrecting(false)} />
            </li>
        )
    }

    return (
        <li className={`flex ${message.isMine ? 'justify-end' : 'justify-start'}`}>
            <article className={`max-w-[85%] rounded-xl border px-4 py-3 ${message.isMine
                ? 'border-blue-200 bg-blue-50'
                : 'border-slate-200 bg-white'}`}
            >
                <p className="flex flex-wrap items-baseline gap-x-2 text-xs text-slate-500">
                    <span className="text-sm font-medium text-slate-900">{name}</span>
                    <time dateTime={message.sentAt}>{formatDateTime(message.sentAt, i18n.language)}</time>
                    {message.editedAt && (
                        <span>
                            {t('questions.correct.edited')}{' '}
                            <time dateTime={message.editedAt}>{formatDateTime(message.editedAt, i18n.language)}</time>
                        </span>
                    )}
                </p>
                <p className="mt-1 text-sm break-words whitespace-pre-wrap text-slate-700">{message.text}</p>
                {correctIn && (
                    <button
                        ref={correctButton}
                        type="button"
                        onClick={() => setCorrecting(true)}
                        className="mt-2 text-xs font-medium text-blue-700 hover:underline"
                    >
                        {t('questions.correct.action')}
                    </button>
                )}
            </article>
        </li>
    )
}

interface ActionProps {
    course: QuestionCourse
    role: QuestionRole
    questionId: string
}

function CorrectionForm({ course, questionId, message, onClose }: Pick<ActionProps, 'course' | 'questionId'> & {
    message: QuestionMessage
    onClose: () => void
}) {
    const { t } = useTranslation()
    const { showToast } = useToast()
    const correct = useCorrectReply(course, questionId)

    return (
        <QuestionTextForm
            label={t('questions.correct.label')}
            sendLabel={t('common.save')}
            limit={QUESTION_LIMITS.reply}
            rows={4}
            autoFocus
            initialText={message.text}
            error={correct.error ? t(getQuestionErrorKey(correct.error)) : null}
            onSend={async text => {
                await correct.mutateAsync({ messageId: message.id, text })
                showToast(t('questions.correct.done'))
                onClose()
            }}
            onCancel={onClose}
        />
    )
}

function DeleteQuestion({ course, questionId, allowed, hasReply }: Pick<ActionProps, 'course' | 'questionId'> & {
    allowed: boolean
    hasReply: boolean
}) {
    const { t } = useTranslation()
    const { showToast } = useToast()
    const [, setSearchParams] = useSearchParams()
    const [open, setOpen] = useState(false)
    const remove = useDeleteQuestion(course, questionId, () => {
        showToast(t('questions.delete.done'))
        setSearchParams(params => {
            params.delete('question')
            return params
        }, { replace: true })
    })

    // A reply can arrive while the dialog is open: it stays and says why nothing can be deleted.
    const error = remove.error
        ? getQuestionErrorKey(remove.error)
        : hasReply ? 'questions.errors.hasReply' : null

    if (!allowed && !open) {
        return null
    }

    return (
        <>
            <button
                type="button"
                onClick={() => {
                    remove.reset()
                    setOpen(true)
                }}
                className="rounded-lg border border-red-200 bg-white px-3 py-1.5 text-sm font-medium text-red-700 hover:bg-red-50"
            >
                {t('questions.delete.action')}
            </button>
            <ConfirmDialog
                open={open}
                title={t('questions.delete.title')}
                message={t('questions.delete.message')}
                confirmLabel={t('questions.delete.confirm')}
                destructive
                pending={remove.isPending}
                confirmDisabled={!allowed}
                error={error && t(error)}
                onConfirm={() => remove.mutate()}
                onCancel={() => setOpen(false)}
            />
        </>
    )
}

function ResolveButton({ course, role, questionId, lastMessageId, onResolved }: ActionProps & {
    /** The newest message on the screen. */
    lastMessageId: string
    onResolved: () => void
}) {
    const { t } = useTranslation()
    const { showToast } = useToast()
    const resolve = useResolveQuestion(course, questionId, role)

    const submit = async () => {
        try {
            await resolve.mutateAsync(lastMessageId)
            onResolved()
            showToast(t('questions.resolve.done'))
        } catch {
            // Shown below.
        }
    }

    return (
        <div className="space-y-2">
            <button
                type="button"
                onClick={() => void submit()}
                disabled={resolve.isPending}
                className="rounded-lg border border-slate-300 bg-white px-3 py-1.5 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:opacity-50"
            >
                {t('questions.resolve.action')}
            </button>
            {resolve.error && (
                <p role="alert" className="text-sm text-red-700">{t(getQuestionErrorKey(resolve.error))}</p>
            )}
        </div>
    )
}

function MessageForm({ course, role, questionId }: ActionProps) {
    const { t } = useTranslation()
    const send = useSendMessage(course, questionId, role)
    const texts = role === 'teacher' ? 'questions.reply' : 'questions.followUp'

    return (
        <QuestionTextForm
            label={t(`${texts}.label`)}
            sendLabel={t(`${texts}.send`)}
            limit={role === 'teacher' ? QUESTION_LIMITS.reply : QUESTION_LIMITS.studentMessage}
            rows={4}
            error={send.error ? t(getQuestionErrorKey(send.error)) : null}
            onSend={text => send.mutateAsync(text)}
        />
    )
}
