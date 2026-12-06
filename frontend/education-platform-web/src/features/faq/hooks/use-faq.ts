import { useQuery } from '@tanstack/react-query'

import { faqApi } from '../api/faq-api'

export const faqQueryKeys = {
    all: ['faq'] as const,

    list: (courseId: string) => [...faqQueryKeys.all, courseId] as const,
}

export function useFaq(courseId: string) {
    return useQuery({
        queryKey: faqQueryKeys.list(courseId),
        queryFn: () => faqApi.getFaq(courseId),
        enabled: Boolean(courseId),
    })
}
