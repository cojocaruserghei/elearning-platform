import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../i18n'
import i18n from 'i18next'
import { ToastProvider } from '../components/ui/Toast'
import type { ChatStatus } from '../features/live-classes/hooks/use-classroom-chat'
import type { WatchStatus } from '../features/live-classes/hooks/use-watch-classroom'
import WatchClassroomPage from './WatchClassroomPage'

// 016 US3, contracts/admin-ui.md "View-only screen". The LiveKit room and the chat poll are stubbed.

const state = vi.hoisted(() => ({
    watchStatus: 'connected' as WatchStatus,
    chatStatus: 'ready' as ChatStatus,
    canPlayAudio: true,
    retry: vi.fn(),
    disconnect: vi.fn(),
    startAudio: vi.fn(),
}))

vi.mock('../features/live-classes/hooks/use-watch-classroom', () => ({
    useWatchClassroom: () => ({
        status: state.watchStatus,
        session: {
            classroomId: 'room1',
            courseId: 'c1',
            sessionId: 's1',
            courseTitle: 'Algebra I',
            sessionTitle: 'Week 3',
            startedAt: new Date(Date.now() - 8 * 60_000).toISOString(),
            expiresAt: new Date(Date.now() + 3_600_000).toISOString(),
        },
        tiles: [],
        audio: [],
        canPlayAudio: state.canPlayAudio,
        startAudio: state.startAudio,
        retry: state.retry,
        disconnect: state.disconnect,
    }),
}))

vi.mock('../features/live-classes/hooks/use-classroom-chat', () => ({
    useClassroomChat: () => ({
        messages: [{ id: 'm1', senderId: 'u1', senderDisplayName: 'Sam', content: 'Hello class', sentAt: '2026-12-06T09:01:00Z' }],
        status: state.chatStatus,
        hasEarlier: false,
        isLoadingEarlier: false,
        loadEarlier: vi.fn(),
    }),
}))

function renderPage() {
    render(
        <QueryClientProvider client={new QueryClient()}>
            <ToastProvider>
                <MemoryRouter initialEntries={['/live-classes/room1/watch']}>
                    <Routes>
                        <Route path="/live-classes" element={<p>Live classes list</p>} />
                        <Route path="/live-classes/:classroomId/watch" element={<WatchClassroomPage />} />
                    </Routes>
                </MemoryRouter>
            </ToastProvider>
        </QueryClientProvider>,
    )
}

describe('WatchClassroomPage', () => {
    beforeEach(async () => {
        state.watchStatus = 'connected'
        state.chatStatus = 'ready'
        state.canPlayAudio = true
        vi.clearAllMocks()
        await i18n.changeLanguage('en')
    })

    it('shows the session, the hidden badge, the stage and the read-only chat', () => {
        renderPage()

        expect(screen.getByText('Algebra I')).toBeInTheDocument()
        expect(screen.getByRole('heading', { name: 'Week 3' })).toBeInTheDocument()
        expect(screen.getByText('8 min')).toBeInTheDocument()
        expect(screen.getByText('Watching (hidden)')).toBeInTheDocument()
        expect(screen.getByText('No one is sharing video yet')).toBeInTheDocument()
        expect(screen.getByText('Hello class')).toBeInTheDocument()
        expect(screen.queryByRole('textbox')).toBeNull()
        expect(screen.getByRole('button', { name: /Finish/ })).toBeInTheDocument()
    })

    it('leaves to the Live classes page', () => {
        renderPage()

        fireEvent.click(screen.getByRole('button', { name: /Leave/ }))

        expect(state.disconnect).toHaveBeenCalled()
        expect(screen.getByText('Live classes list')).toBeInTheDocument()
    })

    it('offers Turn on sound when the browser blocks audio', () => {
        state.canPlayAudio = false
        renderPage()

        fireEvent.click(screen.getByRole('button', { name: /Turn on sound/ }))

        expect(state.startAudio).toHaveBeenCalled()
    })

    it('offers Retry after a lost connection', () => {
        state.watchStatus = 'lost'
        renderPage()

        expect(screen.getByText('Connection lost')).toBeInTheDocument()
        fireEvent.click(screen.getByRole('button', { name: 'Try again' }))

        expect(state.retry).toHaveBeenCalled()
        expect(screen.getByRole('link', { name: 'Back to live classes' })).toHaveAttribute('href', '/live-classes')
    })

    it('shows that the session ended when the chat says so, and disconnects', () => {
        state.chatStatus = 'ended'
        renderPage()

        expect(screen.getByText('This session has ended')).toBeInTheDocument()
        expect(state.disconnect).toHaveBeenCalled()
        expect(screen.queryByRole('button', { name: /Finish/ })).toBeNull()
    })

    it('shows the permission message and disconnects when access is lost', () => {
        state.chatStatus = 'forbidden'
        renderPage()

        expect(screen.getByText('You no longer have access to this session.')).toBeInTheDocument()
        expect(state.disconnect).toHaveBeenCalled()
    })
})
