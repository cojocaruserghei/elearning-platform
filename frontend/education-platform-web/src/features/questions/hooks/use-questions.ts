import { keepPreviousData, useInfiniteQuery, useQuery } from '@tanstack/react-query'

import { questionsApi } from '../api/questions-api'
import { isQuestionGone } from '../question-errors'
import { QUESTIONS_PAGE_SIZE, type QuestionStatus } from '../types'

export const questionsQueryKeys = {
    all: ['questions'] as const,

    course: (courseId: string) => [...questionsQueryKeys.all, courseId] as const,

    lists: (courseId: string) => [...questionsQueryKeys.course(courseId), 'list'] as const,

    list: (courseId: string, pageNumber: number, status: QuestionStatus | null) =>
        [...questionsQueryKeys.lists(courseId), status, pageNumber] as const,

    conversation: (courseId: string, questionId: string) =>
        [...questionsQueryKeys.course(courseId), 'conversation', questionId] as const,
}

/** A 404 is an answer, not a glitch, so it isn't tried again. */
const retry = (failureCount: number, error: unknown) => !isQuestionGone(error) && failureCount < 1

/**
 * One page of the student's own questions, or of all of them for the teacher. Returning to the window reads
 * them again (research R14); the app's default doesn't.
 */
export function useQuestions(
    courseId: string,
    { pageNumber = 1, status = null, enabled = true }: {
        pageNumber?: number
        status?: QuestionStatus | null
        enabled?: boolean
    } = {},
) {
    return useQuery({
        queryKey: questionsQueryKeys.list(courseId, pageNumber, status),
        queryFn: () => questionsApi.getQuestions(courseId, pageNumber, QUESTIONS_PAGE_SIZE, status),
        enabled: enabled && Boolean(courseId),
        placeholderData: keepPreviousData,
        refetchOnWindowFocus: true,
        retry,
    })
}

/** A conversation from its newest messages back; `fetchNextPage` loads earlier ones. */
export function useQuestionConversation(courseId: string, questionId: string | null) {
    return useInfiniteQuery({
        queryKey: questionsQueryKeys.conversation(courseId, questionId ?? ''),
        queryFn: ({ pageParam }) => questionsApi.getMessages(courseId, questionId!, pageParam),
        initialPageParam: null as string | null,
        getNextPageParam: last => last.hasEarlier ? last.messages[0]?.id ?? null : null,
        enabled: Boolean(courseId && questionId),
        refetchOnWindowFocus: true,
        retry,
    })
}
