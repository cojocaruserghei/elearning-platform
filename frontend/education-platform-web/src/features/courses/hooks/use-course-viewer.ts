import { useMemo } from 'react'

import { useCurrentUser } from '../../auth/hooks/use-current-user'
import type { CourseViewer } from '../course-actions'

/** The signed-in user as the course pages need them (007 research R10). */
export function useCourseViewer() {
    const { data: currentUser, isLoading, isError } = useCurrentUser()

    const viewer = useMemo(() => {
        if (!currentUser) {
            return null
        }

        const roles = currentUser.roles

        return {
            id: currentUser.id,
            isAdmin: roles.includes('Admin'),
            isTeacher: roles.includes('Teacher'),
        } satisfies CourseViewer & { isTeacher: boolean }
    }, [currentUser])

    return { viewer, isLoading, isError }
}
