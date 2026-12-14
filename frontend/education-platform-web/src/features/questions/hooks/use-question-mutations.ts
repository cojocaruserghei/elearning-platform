import { useMutation, useQueryClient, type InfiniteData } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'

import { useToast } from '../../../components/ui/Toast'
import { ApiError } from '../../../lib/api-client'
import { coursesApi } from '../../courses/api/courses-api'
import { coursesQueryKeys } from '../../courses/hooks/use-courses'
import { enrollmentsApi } from '../../enrollments/api/enrollments-api'
import { enrollmentsQueryKeys } from '../../enrollments/hooks/use-my-course-enrollment'
import { questionsApi } from '../api/questions-api'
import { getQuestionErrorCode, isQuestionGone } from '../question-errors'
import type {
    Question,
    QuestionCourse,
    QuestionMessage,
    QuestionMessagesResponse,
    QuestionRole,
    QuestionSourceInput,
} from '../types'
import { questionsQueryKeys } from './use-questions'

/**
 * The API answers 404 for a missing question, a former teacher and a former student alike, so after one the
 * course and the enrollment are read again to tell which it was (contracts/questions-ui.md "Failures"). The
 * page may then switch to another view, so the reason is a toast, which stays. Other failures leave the
 * screen, and the text in the box, as they are.
 */
function useAfterNotFound(course: QuestionCourse, role: QuestionRole) {
    const { t } = useTranslation()
    const { showToast } = useToast()
    const queryClient = useQueryClient()

    const lostCourse = async () => {
        try {
            const fresh = await queryClient.fetchQuery({
                queryKey: coursesQueryKeys.detail(course.id),
                queryFn: () => coursesApi.getCourseById(course.id),
                staleTime: 0,
            })
            return role === 'teacher' && fresh.teacherId !== course.teacherId
        } catch (error) {
            return error instanceof ApiError && (error.status === 404 || error.status === 403)
        }
    }

    const lostEnrollment = async () => {
        try {
            const enrollment = await queryClient.fetchQuery({
                queryKey: enrollmentsQueryKeys.myCourseEnrollment(course.id),
                queryFn: () => enrollmentsApi.getMyCourseEnrollment(course.id),
                staleTime: 0,
            })
            return enrollment?.status !== 'Active'
        } catch {
            return false
        }
    }

    return async (error: unknown) => {
        if (!isQuestionGone(error)) {
            return
        }

        if (role === 'teacher') {
            if (await lostCourse()) {
                showToast(t('errors.notOwner'), 'error')
            }
        } else if (await lostEnrollment()) {
            showToast(t('questions.errors.notEnrolled'), 'error')
        }

        void queryClient.invalidateQueries({ queryKey: questionsQueryKeys.course(course.id) })
    }
}

export function useAskQuestion(course: QuestionCourse) {
    const queryClient = useQueryClient()
    const afterNotFound = useAfterNotFound(course, 'student')

    return useMutation({
        mutationFn: ({ text, source }: { text: string; source: QuestionSourceInput | null }) =>
            questionsApi.askQuestion(course.id, text, source),
        onSuccess: () => {
            void queryClient.invalidateQueries({ queryKey: questionsQueryKeys.course(course.id) })
        },
        onError: afterNotFound,
    })
}

/** Shows a change at once; the refresh then brings anything else that was written meanwhile. */
function useShowChange(courseId: string, questionId: string) {
    const queryClient = useQueryClient()

    return (question: Question, message?: QuestionMessage) => {
        queryClient.setQueryData<InfiniteData<QuestionMessagesResponse, string | null>>(
            questionsQueryKeys.conversation(courseId, questionId),
            data => data && {
                ...data,
                pages: data.pages.map((page, index) => index === 0
                    ? { ...page, question, messages: message ? [...page.messages, message] : page.messages }
                    : page),
            },
        )
        void queryClient.invalidateQueries({ queryKey: questionsQueryKeys.course(courseId) })
    }
}

/** The teacher's reply or the student's follow-up. */
export function useSendMessage(course: QuestionCourse, questionId: string, role: QuestionRole) {
    const showChange = useShowChange(course.id, questionId)
    const afterNotFound = useAfterNotFound(course, role)

    return useMutation({
        mutationFn: (text: string) => role === 'teacher'
            ? questionsApi.sendReply(course.id, questionId, text)
            : questionsApi.sendFollowUp(course.id, questionId, text),
        onSuccess: ({ question, message }) => showChange(question, message),
        onError: afterNotFound,
    })
}

export function useResolveQuestion(course: QuestionCourse, questionId: string, role: QuestionRole) {
    const queryClient = useQueryClient()
    const showChange = useShowChange(course.id, questionId)
    const afterNotFound = useAfterNotFound(course, role)

    return useMutation({
        mutationFn: (lastMessageId: string) => questionsApi.resolveQuestion(course.id, questionId, lastMessageId),
        onSuccess: question => showChange(question),
        onError: async error => {
            if (getQuestionErrorCode(error) === 'NewMessage') {
                // Waiting for it keeps the button off until the new message is on the screen.
                await queryClient.invalidateQueries({ queryKey: questionsQueryKeys.course(course.id) })
            }
            await afterNotFound(error)
        },
    })
}

/** The teacher's new text for a reply they wrote. The question itself doesn't change. */
export function useCorrectReply(course: QuestionCourse, questionId: string) {
    const queryClient = useQueryClient()
    const afterNotFound = useAfterNotFound(course, 'teacher')

    return useMutation({
        mutationFn: ({ messageId, text }: { messageId: string; text: string }) =>
            questionsApi.correctReply(course.id, questionId, messageId, text),
        onSuccess: corrected => {
            const queryKey = questionsQueryKeys.conversation(course.id, questionId)
            queryClient.setQueryData<InfiniteData<QuestionMessagesResponse, string | null>>(queryKey, data => data && {
                ...data,
                pages: data.pages.map(page => ({
                    ...page,
                    messages: page.messages.map(message => message.id === corrected.id ? corrected : message),
                })),
            })
            void queryClient.invalidateQueries({ queryKey })
        },
        onError: afterNotFound,
    })
}

/** `onDeleted` leaves the conversation; its own query isn't read again, as it would only answer 404. */
export function useDeleteQuestion(course: QuestionCourse, questionId: string, onDeleted: () => void) {
    const queryClient = useQueryClient()
    const afterNotFound = useAfterNotFound(course, 'student')

    return useMutation({
        mutationFn: () => questionsApi.deleteQuestion(course.id, questionId),
        onSuccess: () => {
            onDeleted()
            void queryClient.invalidateQueries({
                queryKey: questionsQueryKeys.conversation(course.id, questionId),
                refetchType: 'none',
            })
            void queryClient.invalidateQueries({ queryKey: questionsQueryKeys.lists(course.id) })
        },
        onError: async error => {
            if (getQuestionErrorCode(error) === 'HasReply') {
                // Shows the reply that came first.
                void queryClient.invalidateQueries({ queryKey: questionsQueryKeys.course(course.id) })
            }
            await afterNotFound(error)
        },
    })
}
