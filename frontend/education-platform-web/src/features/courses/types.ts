import type { CoverUploadStatus } from '../course-covers/types'

export type CourseStatus = 'Draft' | 'Published' | 'Archived'

export interface Course {
    id: string
    title: string
    description: string | null
    teacherId: string
    // 016 FR-004: on list items; null when the teacher has no display name. 027: also on GET /api/courses/{id}.
    teacherDisplayName?: string | null
    // 027 research R7: whether the teacher's account is active; a value for Admins only, null for everyone else.
    teacherIsActive?: boolean | null
    status: CourseStatus
    createdAt: string
    updatedAt: string
    // 019 research R6: the card-size cover (a path for Published courses, a signed link otherwise); null
    // without a cover. The banner and upload status come only with GET /api/courses/{id}.
    coverUrl?: string | null
    coverBannerUrl?: string | null
    // Only for the owner and Admins.
    coverUploadStatus?: CoverUploadStatus | null
}

export interface GetCoursesResponse {
    items: Course[]
    totalCount: number
    pageNumber: number
    pageSize: number
    totalPages: number
}

/** The order of the Courses list (020 contracts/courses-list-api.md). */
export type CourseListSort = 'newest' | 'oldest'

export interface GetCoursesParams {
    pageNumber?: number
    pageSize?: number
    // 016 contracts/courses-list-api.md: optional filters; empty values are not sent.
    // 020: the search matches the title or the teacher's name.
    search?: string
    status?: CourseStatus
    teacherId?: string
    // 020: left out for the default, newest first.
    sort?: CourseListSort
    // 027 FR-017: Admins only; true keeps only courses whose teacher is inactive.
    inactiveTeacher?: boolean
}

/** One session in a schedule clash (027 contracts/course-teacher-api.md section 2). */
export interface ClashSession {
    id: string
    title: string
    startsAt: string
    endsAt: string
}

/** A session of this course that overlaps one of the selected teacher's sessions in another course. */
export interface TeacherClash {
    session: ClashSession
    clashingSession: ClashSession & {
        status: 'Scheduled' | 'Live'
        courseId: string
        courseTitle: string
    }
}

export interface TeacherClashesResponse {
    items: TeacherClash[]
}

/** A user in the teacher-change history; `displayName` is null when the user can't be found. */
export interface HistoryUser {
    id: string
    displayName: string | null
}

/** One teacher change (027 contracts/course-teacher-api.md section 3). */
export interface CourseTeacherChange {
    id: string
    changedAt: string
    changedBy: HistoryUser
    previousTeacher: HistoryUser
    newTeacher: HistoryUser
}

export interface CourseTeacherChangesResponse {
    items: CourseTeacherChange[]
}

/** The body of POST /api/courses (007 contract). Teachers leave `teacherId` out. */
export interface CreateCourseRequest {
    title: string
    description: string | null
    teacherId?: string
}

/** The body of PUT /api/courses/{id}. */
export interface UpdateCourseRequest {
    title: string
    description: string | null
}

/** The course form as the user edits it (data-model.md CourseFormValues). */
export interface CourseFormValues {
    title: string
    description: string
    teacherId: string | null
}

export const COURSE_TITLE_MAX_LENGTH = 200
export const COURSE_DESCRIPTION_MAX_LENGTH = 4000
