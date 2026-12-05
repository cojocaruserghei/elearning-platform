import { useMutation, useQueryClient } from '@tanstack/react-query'

import { catalogQueryKeys } from '../../catalog/hooks/use-catalog-courses'
import { coursesQueryKeys } from '../../courses/hooks/use-courses'
import { shouldRefetchCourse } from '../../../lib/problem-messages'
import { courseSessionsApi } from '../api/course-sessions-api'
import type { CreateSessionRequest, RescheduleSessionRequest, UpdateSessionDetailsRequest } from '../types'
import { courseSessionsQueryKeys } from './use-course-sessions'

export type SessionCommand =
    | { kind: 'plan'; request: CreateSessionRequest }
    | { kind: 'edit'; sessionId: string; request: UpdateSessionDetailsRequest }
    | { kind: 'reschedule'; sessionId: string; request: RescheduleSessionRequest }
    | { kind: 'cancel'; sessionId: string; reason: string }
    | { kind: 'start'; sessionId: string }
    | { kind: 'complete'; sessionId: string }

function run(courseId: string, command: SessionCommand): Promise<unknown> {
    switch (command.kind) {
        case 'plan':
            return courseSessionsApi.createSession(courseId, command.request)
        case 'edit':
            return courseSessionsApi.updateSessionDetails(courseId, command.sessionId, command.request)
        case 'reschedule':
            return courseSessionsApi.rescheduleSession(courseId, command.sessionId, command.request)
        case 'cancel':
            return courseSessionsApi.cancelSession(courseId, command.sessionId, command.reason)
        case 'start':
            return courseSessionsApi.startSession(courseId, command.sessionId)
        case 'complete':
            return courseSessionsApi.completeSession(courseId, command.sessionId)
    }
}

/**
 * Every session command of the Sessions tab (007 US4). A change refreshes the session list and the
 * catalog, which shows upcoming sessions; a 403 or 409 also rereads the course (research R12).
 */
export function useSessionCommand(courseId: string) {
    const queryClient = useQueryClient()

    return useMutation({
        mutationFn: (command: SessionCommand) => run(courseId, command),
        onSuccess: () => Promise.all([
            queryClient.invalidateQueries({ queryKey: courseSessionsQueryKeys.list(courseId) }),
            queryClient.invalidateQueries({ queryKey: catalogQueryKeys.all }),
        ]),
        onError: error => {
            if (shouldRefetchCourse(error)) {
                void queryClient.invalidateQueries({ queryKey: coursesQueryKeys.detail(courseId) })
                void queryClient.invalidateQueries({ queryKey: courseSessionsQueryKeys.list(courseId) })
            }
        },
    })
}
