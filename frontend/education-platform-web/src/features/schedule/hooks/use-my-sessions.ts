import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { useMemo } from 'react'

import { scheduleApi, scheduleKeys } from '../api/schedule-api'
import { isShown } from '../calendar'

export const SCHEDULE_POLL_MS = 60_000

/**
 * The caller's sessions in a request range (010 research R4, R7). The previous range stays on screen
 * while the next one loads, and the data is read again every 60 seconds while the tab is visible, so a
 * session that goes Live shows up within a minute (SC-002).
 */
export function useMySessions(requestFrom: string, requestTo: string) {
    const query = useQuery({
        queryKey: scheduleKeys.range(requestFrom, requestTo),
        queryFn: () => scheduleApi.getMySessions(requestFrom, requestTo),
        placeholderData: keepPreviousData,
        refetchInterval: SCHEDULE_POLL_MS,
        refetchIntervalInBackground: false,
        refetchOnWindowFocus: true,
    })

    const { data, dataUpdatedAt } = query

    // "Now" is the time of the last fetch, so the filter moves forward with each refetch.
    const sessions = useMemo(
        () => (data?.sessions ?? []).filter(session => isShown(session, dataUpdatedAt)),
        [data, dataUpdatedAt],
    )

    return { ...query, sessions }
}
