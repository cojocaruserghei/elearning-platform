import type { Question, QuestionMessage, QuestionMessagesResponse, QuestionsResponse } from '../types'

// Shared fixtures for the 029 screen tests.

export function question(overrides: Partial<Question> = {}): Question {
    return {
        id: 'q1',
        status: 'Waiting',
        text: 'Why retry?',
        createdAt: '2026-12-01T10:00:00Z',
        lastMessageAt: '2026-12-01T10:00:00Z',
        lastMessageId: 'm1',
        messageCount: 1,
        hasReply: false,
        source: null,
        student: null,
        ...overrides,
    }
}

export function message(id: string, overrides: Partial<QuestionMessage> = {}): QuestionMessage {
    return {
        id,
        isReply: false,
        isMine: false,
        authorName: 'Ana Popescu',
        text: `Text ${id}`,
        sentAt: '2026-12-01T10:00:00Z',
        editedAt: null,
        ...overrides,
    }
}

export function questionsPage(items: Question[] = [], overrides: Partial<QuestionsResponse> = {}): QuestionsResponse {
    return {
        items,
        totalCount: items.length,
        pageNumber: 1,
        pageSize: 20,
        totalPages: items.length === 0 ? 0 : 1,
        waitingCount: null,
        ...overrides,
    }
}

export function conversation(
    messages: QuestionMessage[],
    overrides: Partial<Question> = {},
    hasEarlier = false,
): QuestionMessagesResponse {
    return { question: question(overrides), messages, hasEarlier }
}
