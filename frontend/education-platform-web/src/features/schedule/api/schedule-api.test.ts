import { afterEach, describe, expect, it, vi } from 'vitest'

import { apiClient } from '../../../lib/api-client'
import { scheduleApi, scheduleKeys } from './schedule-api'

// 010 contracts/schedule-page.md, Data: one request per range, Scheduled and Live only.
describe('scheduleApi', () => {
    afterEach(() => {
        vi.restoreAllMocks()
    })

    it('asks for the range with both upcoming statuses', async () => {
        const get = vi.spyOn(apiClient, 'get').mockResolvedValue({ sessions: [] })

        await scheduleApi.getMySessions('2026-12-04T22:00:00.000Z', '2026-12-12T22:00:00.000Z')

        const url = new URL(get.mock.calls[0][0] as string, 'http://localhost')
        expect(url.pathname).toBe('/api/me/course-sessions')
        expect(url.searchParams.get('from')).toBe('2026-12-04T22:00:00.000Z')
        expect(url.searchParams.get('to')).toBe('2026-12-12T22:00:00.000Z')
        expect(url.searchParams.getAll('status')).toEqual(['Scheduled', 'Live'])
    })

    it('keys each range on its own', () => {
        expect(scheduleKeys.range('a', 'b')).toEqual(['me', 'course-sessions', 'a', 'b'])
    })
})
