import { tokenStorage } from '../../auth/token-storage'
import { useCurrentUser } from '../../auth/hooks/use-current-user'
import { useMyCourseEnrollment } from '../../enrollments/hooks/use-my-course-enrollment'

export type EnrollState =
    | 'loading'
    | 'guest'
    | 'staff'
    | 'can-enroll'
    | 'enrolled'
    | 'removed'
    | 'error'

/**
 * Works out the enroll button state for one course (006 FR-011), following the table in
 * contracts/catalog-api.md. Only a signed-in Student asks the server for their enrollment.
 */
export function useEnrollState(courseId: string): EnrollState {
    const signedIn = Boolean(tokenStorage.getAccessToken())
    const currentUser = useCurrentUser({ enabled: signedIn })

    const isStudent = currentUser.data?.roles.includes('Student') ?? false
    const enrollment = useMyCourseEnrollment(courseId, signedIn && isStudent)

    if (!signedIn) {
        return 'guest'
    }

    if (currentUser.isPending) {
        return 'loading'
    }

    if (currentUser.isError) {
        return 'error'
    }

    if (!isStudent) {
        return 'staff'
    }

    if (enrollment.isPending) {
        return 'loading'
    }

    if (enrollment.isError) {
        return 'error'
    }

    const current = enrollment.data

    if (!current) {
        return 'can-enroll'
    }

    if (current.status === 'Active') {
        return 'enrolled'
    }

    return current.isBlocked ? 'removed' : 'can-enroll'
}
