import { apiClient } from '../../../lib/api-client'
import type { FaqItem, FaqItemInput, FaqResponse } from '../types'

const base = (courseId: string) => `/api/courses/${encodeURIComponent(courseId)}/faq`

export const faqApi = {
    getFaq(courseId: string): Promise<FaqResponse> {
        return apiClient.get<FaqResponse>(base(courseId))
    },

    addItem(courseId: string, input: FaqItemInput): Promise<FaqItem> {
        return apiClient.post<FaqItem>(base(courseId), input)
    },

    updateItem(courseId: string, itemId: string, input: FaqItemInput): Promise<void> {
        return apiClient.put<void>(`${base(courseId)}/${encodeURIComponent(itemId)}`, input)
    },

    /** Every entry ID of the course, in the new order. */
    reorder(courseId: string, itemIds: string[]): Promise<void> {
        return apiClient.put<void>(`${base(courseId)}/order`, { itemIds })
    },

    deleteItem(courseId: string, itemId: string): Promise<void> {
        return apiClient.delete<void>(`${base(courseId)}/${encodeURIComponent(itemId)}`)
    },
}
