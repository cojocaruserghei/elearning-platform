// Mirrors specs/006-public-course-catalog/contracts/catalog-api.md.

export type CatalogSessionStatus = 'Scheduled' | 'Live'

export interface CatalogCourseItem {
    id: string
    title: string
    excerpt: string | null
    teacherDisplayName: string
    nextSessionStartsAt: string | null
    upcomingSessionCount: number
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
}

export interface CatalogListParams {
    page: number
    pageSize: number
}
