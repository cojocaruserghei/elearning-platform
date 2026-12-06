import { keepPreviousData, useQuery } from '@tanstack/react-query'

import { liveClassesApi } from '../api/live-classes-api'

export const liveClassesQueryKeys = {
    all: ['live-classes'] as const,

    lists: () => [...liveClassesQueryKeys.all, 'list'] as const,

    list: (page: number) => [...liveClassesQueryKeys.lists(), page] as const,
}

// 016 research R9: refresh every 30 seconds and on window focus, so a change shows within 60 seconds.
export const LIVE_SESSIONS_REFRESH_MS = 30_000

export function useLiveSessions(page: number) {
    return useQuery({
        queryKey: liveClassesQueryKeys.list(page),
        queryFn: () => liveClassesApi.listLiveSessions(page),
        refetchInterval: LIVE_SESSIONS_REFRESH_MS,
        refetchOnWindowFocus: true,
        placeholderData: keepPreviousData,
    })
}
