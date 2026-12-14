import { apiClient } from '../../../lib/api-client'
import type {
    Question,
    QuestionMessage,
    QuestionMessageSentResponse,
    QuestionMessagesResponse,
    QuestionSourceInput,
    QuestionsResponse,
    QuestionStatus,
} from '../types'

const base = (courseId: string) => `/api/courses/${encodeURIComponent(courseId)}/questions`

const one = (courseId: string, questionId: string) => `${base(courseId)}/${encodeURIComponent(questionId)}`

export const questionsApi = {
    getQuestions(
        courseId: string,
        pageNumber: number,
        pageSize: number,
        status: QuestionStatus | null = null,
    ): Promise<QuestionsResponse> {
        const params = new URLSearchParams({ pageNumber: String(pageNumber), pageSize: String(pageSize) })
        if (status) {
            params.set('status', status)
        }

        return apiClient.get<QuestionsResponse>(`${base(courseId)}?${params}`)
    },

    /** The newest messages, or the ones before `before`. */
    getMessages(courseId: string, questionId: string, before: string | null): Promise<QuestionMessagesResponse> {
        const query = before ? `?${new URLSearchParams({ before })}` : ''

        return apiClient.get<QuestionMessagesResponse>(`${one(courseId, questionId)}/messages${query}`)
    },

    askQuestion(courseId: string, text: string, source: QuestionSourceInput | null): Promise<Question> {
        return apiClient.post<Question>(base(courseId), { text, source })
    },

    sendReply(courseId: string, questionId: string, text: string): Promise<QuestionMessageSentResponse> {
        return apiClient.post<QuestionMessageSentResponse>(`${one(courseId, questionId)}/replies`, { text })
    },

    sendFollowUp(courseId: string, questionId: string, text: string): Promise<QuestionMessageSentResponse> {
        return apiClient.post<QuestionMessageSentResponse>(`${one(courseId, questionId)}/follow-ups`, { text })
    },

    /** `lastMessageId`: the newest message on the screen, so nobody closes a message they haven't seen. */
    resolveQuestion(courseId: string, questionId: string, lastMessageId: string): Promise<Question> {
        return apiClient.post<Question>(`${one(courseId, questionId)}/resolve`, { lastMessageId })
    },

    correctReply(courseId: string, questionId: string, messageId: string, text: string): Promise<QuestionMessage> {
        return apiClient.put<QuestionMessage>(
            `${one(courseId, questionId)}/replies/${encodeURIComponent(messageId)}`,
            { text },
        )
    },

    deleteQuestion(courseId: string, questionId: string): Promise<void> {
        return apiClient.delete<void>(one(courseId, questionId))
    },
}
