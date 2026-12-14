import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useParams, useSearchParams } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'

import { PageContainer } from '../components/ui/PageContainer'
import { classroomApi, classroomQueryKeys } from '../features/classroom/api/classroom-api'
import { ChatMessageItem } from '../features/classroom/components/ChatMessageItem'
import { ClassroomStatus } from '../features/classroom/components/ClassroomStatus'
import { joinFailureOf } from '../features/classroom/join-errors'

const SESSION_CHAT_PAGE_SIZE = 50

/**
 * The read-only chat of a finished session (017 FR-011a, research R7; contracts/classroom-ui.md "Session
 * chat page"): titles, date, and the messages oldest first, a page at a time. Access is checked by the
 * history call, so it works the same for the teacher, Admins and the course's Active students.
 * `?message=` opens the page with that message and marks it (029).
 */
function SessionChat({ classroomId, messageId }: { classroomId: string; messageId: string | null }) {
    const { t, i18n } = useTranslation()
    // Null until a page is chosen here: the one with the linked message, which the API finds, or the first.
    const [chosenPage, setChosenPage] = useState<number | null>(null)
    const details = useQuery({
        queryKey: classroomQueryKeys.detail(classroomId),
        queryFn: () => classroomApi.getClassroom(classroomId),
        retry: false,
    })
    const messages = useQuery({
        queryKey: [...classroomQueryKeys.detail(classroomId), 'messages', chosenPage ?? { messageId }],
        queryFn: () => classroomApi.getClassroomMessages(
            classroomId,
            chosenPage ?? 1,
            SESSION_CHAT_PAGE_SIZE,
            chosenPage === null ? messageId : null,
        ),
        retry: false,
        placeholderData: previous => previous,
    })

    const error = details.error ?? messages.error

    if (error) {
        const failure = joinFailureOf(error)
        if (failure === 'notFound' || failure === 'noAccess') {
            return <PageContainer><ClassroomStatus kind={failure} /></PageContainer>
        }

        // A server or network failure is not a missing permission: offer to try again.
        const retry = () => {
            void details.refetch()
            void messages.refetch()
        }
        return <PageContainer><ClassroomStatus kind="lost" onRetry={retry} /></PageContainer>
    }

    if (!details.data || !messages.data) {
        return <PageContainer><ClassroomStatus kind="loading" /></PageContainer>
    }

    const classroom = details.data
    const page = messages.data
    const pageNumber = chosenPage ?? page.pageNumber
    const date = new Intl.DateTimeFormat(i18n.language, { dateStyle: 'full' }).format(new Date(classroom.startsAt))
    const totalPages = Math.max(1, page.totalPages)

    return (
        <PageContainer>
            <header className="mb-5 space-y-1">
                <p className="truncate text-sm text-slate-500">{classroom.courseTitle}</p>
                <h1 className="truncate text-xl font-semibold text-slate-900">
                    {t('classroom.chatPage.title', { session: classroom.sessionTitle })}
                </h1>
                <p className="text-sm text-slate-600">{date}</p>
                <Link to={`/courses/${classroom.courseId}`} className="inline-block text-sm font-medium text-blue-700 hover:underline">
                    {t('classroom.states.backToCourse')}
                </Link>
            </header>

            <section aria-labelledby="session-chat-title" className="rounded-xl border border-slate-200 bg-white p-4">
                <h2 id="session-chat-title" className="sr-only">{t('classroom.chat.title')}</h2>

                {page.items.length === 0
                    ? <p className="text-sm text-slate-500">{t('classroom.chat.empty')}</p>
                    : (
                        <ul className="space-y-3">
                            {page.items.map(message => (
                                <ChatMessageItem
                                    key={message.id}
                                    courseId={classroom.courseId}
                                    message={message}
                                    withDate
                                    linked={message.id !== messageId ? undefined : chosenPage === null ? 'shown' : 'marked'}
                                />
                            ))}
                        </ul>
                    )}

                {totalPages > 1 && (
                    <nav aria-label={t('classroom.chatPage.pages')} className="mt-4 flex items-center justify-between text-sm">
                        <button
                            type="button"
                            disabled={pageNumber <= 1}
                            onClick={() => setChosenPage(pageNumber - 1)}
                            className="rounded-lg border border-slate-300 px-3 py-1.5 disabled:opacity-40"
                        >
                            {t('classroom.chatPage.earlier')}
                        </button>
                        <span>{t('classroom.stage.page', { page: pageNumber, total: totalPages })}</span>
                        <button
                            type="button"
                            disabled={pageNumber >= totalPages}
                            onClick={() => setChosenPage(pageNumber + 1)}
                            className="rounded-lg border border-slate-300 px-3 py-1.5 disabled:opacity-40"
                        >
                            {t('classroom.chatPage.later')}
                        </button>
                    </nav>
                )}
            </section>
        </PageContainer>
    )
}

export default function SessionChatPage() {
    const { classroomId } = useParams<{ classroomId: string }>()
    const [searchParams] = useSearchParams()
    const messageId = searchParams.get('message')

    if (!classroomId) {
        return null
    }

    return <SessionChat key={`${classroomId} ${messageId}`} classroomId={classroomId} messageId={messageId} />
}
