import { describe, expect, it } from 'vitest'

import { getSessionActions } from './session-actions'
import type { CourseSessionStatus } from './types'

const startsAt = '2026-12-06T10:00:00Z'
const endsAt = '2026-12-06T11:00:00Z'
const session = (status: CourseSessionStatus) => ({ status, startsAt, endsAt })
const at = (iso: string) => new Date(iso)

// data-model.md "Session actions" (research R13).
describe('getSessionActions', () => {
    it('offers edit, reschedule and cancel for a Scheduled session before its start window', () => {
        expect(getSessionActions(session('Scheduled'), 'Published', at('2026-12-06T09:44:59Z')))
            .toEqual(['edit', 'reschedule', 'cancel'])
    })

    it.each(['2026-12-06T09:45:00Z', '2026-12-06T10:30:00Z', '2026-12-06T11:00:00Z'])(
        'adds start inside the window: %s',
        now => {
            expect(getSessionActions(session('Scheduled'), 'Published', at(now)))
                .toEqual(['edit', 'reschedule', 'cancel', 'start'])
        },
    )

    it('drops start after the end', () => {
        expect(getSessionActions(session('Scheduled'), 'Published', at('2026-12-06T11:00:01Z')))
            .not.toContain('start')
    })

    it('offers only complete for a Live session', () => {
        expect(getSessionActions(session('Live'), 'Published', at('2026-12-06T10:30:00Z'))).toEqual(['complete'])
    })

    it.each<CourseSessionStatus>(['Completed', 'Cancelled'])('offers nothing for %s', status => {
        expect(getSessionActions(session(status), 'Published', at('2026-12-06T10:30:00Z'))).toEqual([])
    })

    it('offers nothing on an Archived course', () => {
        expect(getSessionActions(session('Scheduled'), 'Archived', at('2026-12-06T10:30:00Z'))).toEqual([])
        expect(getSessionActions(session('Live'), 'Archived', at('2026-12-06T10:30:00Z'))).toEqual([])
    })

    it('works on a Draft course too', () => {
        expect(getSessionActions(session('Scheduled'), 'Draft', at('2026-12-05T10:00:00Z')))
            .toEqual(['edit', 'reschedule', 'cancel'])
    })
})
