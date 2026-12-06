// Mirrors EnrollmentResponse from 002, with isBlocked added by 006 (contracts/catalog-api.md).

export type EnrollmentStatus = 'Active' | 'Withdrawn'

export interface Enrollment {
    id: string
    courseId: string
    studentId: string
    status: EnrollmentStatus
    enrolledAt: string
    withdrawnAt: string | null
    isBlocked: boolean
}

/** One student in a course's roster (007 contract, Roster; data-model.md RosterEntry). */
export interface RosterEntry {
    studentId: string
    displayName: string
    /** 014: signed avatar link, or null for initials. */
    avatarUrl: string | null
    /** Present only for Admins (002 FR-009c). */
    email: string | null
    status: EnrollmentStatus
    enrolledAt: string
    withdrawnAt: string | null
    /** True for a student removed by staff who can't enroll again until the block is lifted. */
    isBlocked: boolean
}

export interface CourseRosterResponse {
    items: RosterEntry[]
    totalCount: number
    pageNumber: number
    pageSize: number
    totalPages: number
}

/** What the roster shows: a blocked withdrawal is a removal by staff. */
export type RosterDisplayStatus = 'Active' | 'Withdrawn' | 'Removed'

export function rosterDisplayStatus(entry: Pick<RosterEntry, 'status' | 'isBlocked'>): RosterDisplayStatus {
    if (entry.status === 'Active') {
        return 'Active'
    }

    return entry.isBlocked ? 'Removed' : 'Withdrawn'
}
