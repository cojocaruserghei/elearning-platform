import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'

import { useToast } from '../../../components/ui/Toast'
import { getProblemMessageKey } from '../../../lib/problem-messages'
import { courseSessionsApi } from '../../course-sessions/api/course-sessions-api'
import { courseSessionsQueryKeys } from '../../course-sessions/hooks/use-course-sessions'
import { liveNowQueryKeys } from './use-live-now'

interface StartTarget {
    courseId: string
    sessionId: string
}

/**
 * Start from the Live Now list (018 FR-008, research R3): the same request and messages as the course page.
 * Either way the list refreshes, so a session started elsewhere or outside its window shows its real state.
 */
export function useStartFromLiveNow() {
    const queryClient = useQueryClient()
    const { showToast } = useToast()
    const { t } = useTranslation()

    return useMutation({
        mutationFn: ({ courseId, sessionId }: StartTarget) => courseSessionsApi.startSession(courseId, sessionId),
        onError: error => showToast(t(getProblemMessageKey('startSession', error))),
        onSettled: (_data, _error, { courseId }) => Promise.all([
            queryClient.invalidateQueries({ queryKey: liveNowQueryKeys.all }),
            queryClient.invalidateQueries({ queryKey: courseSessionsQueryKeys.list(courseId) }),
        ]),
    })
}
