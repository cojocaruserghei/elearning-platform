import { useMutation, useQueryClient } from '@tanstack/react-query'

import { shouldRefetchCourse } from '../../../lib/problem-messages'
import { coursesQueryKeys } from '../../courses/hooks/use-courses'
import { faqApi } from '../api/faq-api'
import type { FaqItemInput, FaqResponse } from '../types'
import { faqQueryKeys } from './use-faq'

function useFaqInvalidation(courseId: string) {
    const queryClient = useQueryClient()

    return {
        queryClient,
        refresh: () => queryClient.invalidateQueries({ queryKey: faqQueryKeys.list(courseId) }),
        onError: (error: unknown) => {
            if (shouldRefetchCourse(error)) {
                void queryClient.invalidateQueries({ queryKey: coursesQueryKeys.detail(courseId) })
            }
        },
    }
}

export function useAddFaqItem(courseId: string) {
    const { refresh, onError } = useFaqInvalidation(courseId)

    return useMutation({
        mutationFn: (input: FaqItemInput) => faqApi.addItem(courseId, input),
        onSuccess: refresh,
        onError,
    })
}

export function useUpdateFaqItem(courseId: string) {
    const { refresh, onError } = useFaqInvalidation(courseId)

    return useMutation({
        mutationFn: ({ itemId, input }: { itemId: string; input: FaqItemInput }) =>
            faqApi.updateItem(courseId, itemId, input),
        onSuccess: refresh,
        onError,
    })
}

export function useDeleteFaqItem(courseId: string) {
    const { refresh, onError } = useFaqInvalidation(courseId)

    return useMutation({
        mutationFn: (itemId: string) => faqApi.deleteItem(courseId, itemId),
        onSuccess: refresh,
        onError: error => {
            void refresh()
            onError(error)
        },
    })
}

/**
 * Move up/down: sends the full new order and shows it at once; on error the list rolls back
 * (contracts/course-content-ui.md, FAQ staff).
 */
export function useReorderFaq(courseId: string) {
    const { queryClient, refresh, onError } = useFaqInvalidation(courseId)
    const key = faqQueryKeys.list(courseId)

    return useMutation({
        mutationFn: (itemIds: string[]) => faqApi.reorder(courseId, itemIds),
        onMutate: async itemIds => {
            await queryClient.cancelQueries({ queryKey: key })
            const previous = queryClient.getQueryData<FaqResponse>(key)

            if (previous) {
                const byId = new Map(previous.items.map(item => [item.id, item]))
                const items = itemIds.flatMap((id, index) => {
                    const item = byId.get(id)
                    return item ? [{ ...item, sortOrder: index }] : []
                })
                queryClient.setQueryData<FaqResponse>(key, { items })
            }

            return { previous }
        },
        onError: (error, _itemIds, context) => {
            if (context?.previous) {
                queryClient.setQueryData(key, context.previous)
            }

            onError(error)
        },
        onSettled: refresh,
    })
}
