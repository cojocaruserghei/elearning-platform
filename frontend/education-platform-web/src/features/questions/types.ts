import type { Course } from '../courses/types'

// 029 contracts/questions-api.md.

export type QuestionStatus = 'Waiting' | 'Answered' | 'Resolved'

export type QuestionSourceKind = 'Recording' | 'Document' | 'Faq' | 'ChatMessage'

export interface QuestionSource {
    kind: QuestionSourceKind
    itemId: string
    title: string
    timeSeconds: number | null
    classroomId: string | null
    senderName: string | null
    excerpt: string | null
    /** False once the item is gone. */
    available: boolean
}

/** What a new question points to. */
export interface QuestionSourceInput {
    kind: QuestionSourceKind
    itemId: string
    timeSeconds?: number
}

export interface QuestionStudent {
    id: string
    displayName: string | null
    isEnrolled: boolean
}

export interface Question {
    id: string
    status: QuestionStatus
    /** The first message. */
    text: string
    createdAt: string
    lastMessageAt: string
    lastMessageId: string
    messageCount: number
    hasReply: boolean
    source: QuestionSource | null
    /** Only for the teacher. */
    student: QuestionStudent | null
}

export interface QuestionMessage {
    id: string
    isReply: boolean
    isMine: boolean
    authorName: string | null
    text: string
    sentAt: string
    editedAt: string | null
}

export interface QuestionsResponse {
    items: Question[]
    totalCount: number
    pageNumber: number
    pageSize: number
    totalPages: number
    /** Null for a student. */
    waitingCount: number | null
}

/** One part of a conversation, oldest message first. */
export interface QuestionMessagesResponse {
    question: Question
    messages: QuestionMessage[]
    hasEarlier: boolean
}

export interface QuestionMessageSentResponse {
    question: Question
    message: QuestionMessage
}

/** Which side of the conversation the viewer is on. */
export type QuestionRole = 'student' | 'teacher'

/** What the questions screens need to know about the course. */
export type QuestionCourse = Pick<Course, 'id' | 'status' | 'teacherId'>

export const QUESTION_LIMITS = { studentMessage: 2000, reply: 4000 } as const

export const QUESTIONS_PAGE_SIZE = 20
