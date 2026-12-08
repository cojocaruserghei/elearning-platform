import { screen } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../../../../i18n'
import i18n from 'i18next'
import { renderAt, session, stubApis } from './enrolled-test-utils'
import { UpNextCard } from './UpNextCard'

// 021 T008: FR-012, FR-013, research R4.

describe('UpNextCard', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        await i18n.changeLanguage('en')
    })

    it('offers Join session for a Live session', async () => {
        stubApis({
            sessions: [
                session('next', 'Scheduled', '2026-12-09T10:00:00Z'),
                session('now', 'Live', '2026-12-08T10:00:00Z', { classroomId: 'room1' }),
            ],
        })

        renderAt(<UpNextCard courseId="c1" />)

        const join = await screen.findByRole('link', { name: /Join session/ })
        expect(join).toHaveAttribute('href', '/classrooms/room1')
        expect(screen.getByText('Session now')).toBeInTheDocument()
        expect(screen.getByText('Live')).toBeInTheDocument()
    })

    it('shows the next Scheduled session without Join', async () => {
        stubApis({
            sessions: [
                session('done', 'Completed', '2026-12-01T10:00:00Z'),
                session('later', 'Scheduled', '2026-12-20T10:00:00Z'),
                session('soon', 'Scheduled', '2026-12-10T10:00:00Z'),
            ],
        })

        renderAt(<UpNextCard courseId="c1" />)

        expect(await screen.findByText('Session soon')).toBeInTheDocument()
        expect(screen.getByText('Scheduled')).toBeInTheDocument()
        expect(screen.getByText('You can join once the teacher starts the session.')).toBeInTheDocument()
        expect(screen.queryByRole('link', { name: /Join session/ })).not.toBeInTheDocument()
    })

    it('says no session is planned when none is Live or Scheduled', async () => {
        stubApis({ sessions: [session('done', 'Completed', '2026-12-01T10:00:00Z')] })

        renderAt(<UpNextCard courseId="c1" />)

        expect(await screen.findByText('No session is planned yet.')).toBeInTheDocument()
    })

    it('shows the sessions error with Retry', async () => {
        stubApis({ sessions: 'error' })

        renderAt(<UpNextCard courseId="c1" />)

        expect(await screen.findByText(/Sessions could not be loaded/)).toBeInTheDocument()
        expect(screen.getByRole('button', { name: 'Try again' })).toBeInTheDocument()
    })
})
