// Mirrors specs/006-public-course-catalog/contracts/catalog-api.md.

export type CatalogSessionStatus = 'Scheduled' | 'Live'

export interface CatalogCourseItem {
    id: string
    title: string
    // One line of inline Markdown (bold, italics, code); render it with MarkdownPreview.
    excerpt: string | null
    teacherDisplayName: string
    nextSessionStartsAt: string | null
    upcomingSessionCount: number
    // 019: the card-size cover's path; null without a cover.
    coverUrl: string | null
}

export interface CatalogCourseList {
    items: CatalogCourseItem[]
    totalCount: number
    pageNumber: number
    pageSize: number
    totalPages: number
}

export interface CatalogSession {
    id: string
    title: string
    startsAt: string
    endsAt: string
    status: CatalogSessionStatus
}

export interface CatalogCourseDetails {
    id: string
    title: string
    description: string | null
    teacherDisplayName: string
    nextSessionStartsAt: string | null
    sessions: CatalogSession[]
    coverUrl: string | null
    coverBannerUrl: string | null
}

/** The catalog's order (020 contracts/catalog-list-api.md); `next` is the default. */
export type CatalogSortOption = 'next' | 'newest' | 'oldest'

export interface CatalogListParams {
    page: number
    pageSize: number
    // 020: matches the title or the teacher's name; an empty search is not sent.
    search?: string
    // 020: left out for the default, next session.
    sort?: CatalogSortOption
}
