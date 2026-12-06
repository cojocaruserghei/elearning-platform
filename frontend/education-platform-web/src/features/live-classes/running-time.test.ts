import { describe, expect, it } from 'vitest'

import { getRunningTime, runningTimeLabel } from './running-time'

const startedAt = '2026-12-06T08:00:00Z'
const at = (minutes: number) => Date.parse(startedAt) + minutes * 60_000

describe('running time', () => {
    it('counts whole minutes', () => {
        expect(getRunningTime(startedAt, at(8.9))).toEqual({ hours: 0, minutes: 8 })
    })

    it('never goes negative when the clock is behind', () => {
        expect(getRunningTime(startedAt, at(-3))).toEqual({ hours: 0, minutes: 0 })
    })

    it('labels minutes only below an hour', () => {
        expect(runningTimeLabel(startedAt, at(8))).toEqual({ key: 'liveClasses.runningMinutes', values: { minutes: 8 } })
    })

    it('labels hours with two-digit minutes', () => {
        expect(runningTimeLabel(startedAt, at(65))).toEqual({
            key: 'liveClasses.runningHours',
            values: { hours: 1, minutes: '05' },
        })
    })
})
