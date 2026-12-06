import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'

import { useToast } from '../../../components/ui/Toast'
import { liveClassesApi } from '../api/live-classes-api'
import { classifyFinishError, isIgnoredFinishError } from '../finish-errors'
import { liveClassesQueryKeys } from './use-live-sessions'

export interface FinishSessionTarget {
    courseId: string
    sessionId: string
}

// Sessions this tab has finished, so a second request for one of them stays silent (research R3).
const finishedInThisTab = new Set<string>()

export type FinishOutcome = 'finished' | 'alreadyEnded' | 'failed'

/**
 * Finish from the Live classes page or the view-only screen (016 contracts/live-sessions-api.md "Finish").
 * Success and "already ended" both show a toast and refresh the list; other failures return their
 * translated message to show in the dialog.
 */
export function useFinishSession() {
    const { t } = useTranslation()
    const { showToast } = useToast()
    const queryClient = useQueryClient()

    const mutation = useMutation({
        mutationFn: ({ courseId, sessionId }: FinishSessionTarget) =>
            liveClassesApi.completeSession(courseId, sessionId),
    })

    const finish = async (target: FinishSessionTarget): Promise<{ outcome: FinishOutcome, messageKey: string | null }> => {
        try {
            await mutation.mutateAsync(target)
            finishedInThisTab.add(target.sessionId)
            showToast(t('liveClasses.finished'))

            return { outcome: 'finished', messageKey: null }
        } catch (error) {
            if (isIgnoredFinishError(error, target.sessionId, finishedInThisTab)) {
                return { outcome: 'finished', messageKey: null }
            }

            const { kind, messageKey } = classifyFinishError(error)

            if (kind === 'alreadyEnded') {
                showToast(t('liveClasses.alreadyEnded'))

                return { outcome: 'alreadyEnded', messageKey: null }
            }

            return { outcome: 'failed', messageKey }
        } finally {
            void queryClient.invalidateQueries({ queryKey: liveClassesQueryKeys.lists() })
        }
    }

    return { finish, isPending: mutation.isPending }
}
