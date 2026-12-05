import type { CourseStatus } from './types'

/** Who is looking at the course: enough to decide which actions to offer. */
export interface CourseViewer {
    id: string
    isAdmin: boolean
}

export type CourseAction = 'edit' | 'publish' | 'unpublish' | 'archive' | 'restore' | 'delete'

interface CourseLike {
    teacherId: string
    status: CourseStatus
}

/**
 * Whether the viewer may manage the course (007 research R10). This only decides what the UI shows;
 * the API checks ownership on every call.
 */
export function canManageCourse(course: Pick<CourseLike, 'teacherId'>, viewer: CourseViewer): boolean {
    return viewer.isAdmin || course.teacherId === viewer.id
}

/** The actions offered for a course, per the data-model.md "Course actions" table (research R14). */
export function getCourseActions(course: CourseLike, viewer: CourseViewer): CourseAction[] {
    if (!canManageCourse(course, viewer)) {
        return []
    }

    switch (course.status) {
        case 'Draft':
            return ['edit', 'publish', 'archive', 'delete']
        case 'Published':
            return ['edit', 'unpublish', 'archive']
        case 'Archived':
            return viewer.isAdmin ? ['restore'] : []
        default:
            return []
    }
}
