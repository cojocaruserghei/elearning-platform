import { useQuery } from '@tanstack/react-query'

import { liveNowApi } from '../api/live-now-api'

export const liveNowQueryKeys = {
    all: ['live-now'] as const,
}

// 018 FR-010, SC-004: refresh every 30 seconds and on window focus, so a change shows within a minute.
export const LIVE_NOW_REFRESH_MS = 30_000

export function useLiveNow() {
    return useQuery({
        queryKey: liveNowQueryKeys.all,
        queryFn: () => liveNowApi.get(),
        refetchInterval: LIVE_NOW_REFRESH_MS,
        refetchOnWindowFocus: true,
    })
}
