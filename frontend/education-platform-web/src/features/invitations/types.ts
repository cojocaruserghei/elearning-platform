/** Spec 008 contract types (contracts/course-invitations-api.md). */

/** A student in the invite picker. Emails are never sent (FR-014). */
export interface StudentOption {
    id: string
    displayName: string
    avatarUrl: string | null
}

export interface StudentSearchResponse {
    items: StudentOption[]
    totalCount: number
    pageNumber: number
    pageSize: number
    totalPages: number
}

export type InvitationOutcome =
    | 'invited'
    | 'alreadyEnrolled'
    | 'alreadyInvited'
    | 'declined'
    | 'invalidEmail'
    | 'notAStudent'

export interface InvitationRecipientResult {
    studentId: string | null
    email: string | null
    outcome: InvitationOutcome
    invitationId: string | null
    /** `/catalog/{courseId}?invitation={token}`; only on `invited` rows, and only in this response. */
    link: string | null
}

export interface SendInvitationsRequest {
    studentIds: string[]
    emails: string[]
}

export interface SendInvitationsResponse {
    results: InvitationRecipientResult[]
    invited: number
    skipped: number
    remainingToday: number
}

export const INVITATION_STATUSES = ['Pending', 'Accepted', 'Declined', 'Revoked', 'Expired'] as const

/** The shown status (data-model.md "Validity"). */
export type InvitationStatus = (typeof INVITATION_STATUSES)[number]

export type InvitationKind = 'student' | 'email'

export interface CourseInvitationListItem {
    invitationId: string
    recipientKind: InvitationKind
    studentDisplayName: string | null
    email: string | null
    status: InvitationStatus
    createdAt: string
    respondedAt: string | null
    invitedByDisplayName: string
}

export interface CourseInvitationListResponse {
    items: CourseInvitationListItem[]
    totalCount: number
    pageNumber: number
    pageSize: number
    totalPages: number
}

export interface MyInvitation {
    invitationId: string
    courseId: string
    courseTitle: string
    teacherDisplayName: string
    sentAt: string
}

export interface MyInvitationsResponse {
    items: MyInvitation[]
}

/** What anyone holding the link sees. It never names the recipient. */
export interface InvitationPreview {
    courseId: string
    courseTitle: string
    teacherDisplayName: string
    isUsable: boolean
    kind: InvitationKind
}

/** The invite dialog's form (data-model.md `InviteFormValues`). */
export interface InviteFormValues {
    students: StudentOption[]
    emailsText: string
}

/** FR-013: at most 50 recipients per request. */
export const MAX_RECIPIENTS = 50
