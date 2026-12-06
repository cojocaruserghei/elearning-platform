import { useEffect, useState } from 'react'

/** Whole hours and minutes since `startedAt`, never negative (016 contracts/admin-ui.md). */
export function getRunningTime(startedAt: string, now: number): { hours: number, minutes: number } {
    const elapsedMinutes = Math.max(0, Math.floor((now - Date.parse(startedAt)) / 60_000))

    return { hours: Math.floor(elapsedMinutes / 60), minutes: elapsedMinutes % 60 }
}

/** "1 h 05 min" or "8 min" as translation key and values. */
export function runningTimeLabel(startedAt: string, now: number): { key: string, values: Record<string, string | number> } {
    const { hours, minutes } = getRunningTime(startedAt, now)

    return hours > 0
        ? { key: 'liveClasses.runningHours', values: { hours, minutes: String(minutes).padStart(2, '0') } }
        : { key: 'liveClasses.runningMinutes', values: { minutes } }
}

/** The current time, updated every minute. */
export function useNow(intervalMs = 60_000): number {
    const [now, setNow] = useState(() => Date.now())

    useEffect(() => {
        const timer = window.setInterval(() => setNow(Date.now()), intervalMs)
        return () => window.clearInterval(timer)
    }, [intervalMs])

    return now
}
