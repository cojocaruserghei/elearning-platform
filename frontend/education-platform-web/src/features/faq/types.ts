// Mirrors src/EducationPlatform.Api/Endpoints/Faq/DTO (contracts/faq-api.md).

export interface FaqItem {
    id: string
    question: string
    /** Markdown, rendered by MarkdownContent. */
    answer: string
    sortOrder: number
    updatedAt: string
}

export interface FaqResponse {
    items: FaqItem[]
}

export interface FaqItemInput {
    question: string
    answer: string
}

/** data-model.md CourseFaqItem and research R11. */
export const FAQ_LIMITS = {
    question: 300,
    answer: 4000,
    items: 100,
} as const
