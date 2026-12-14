import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../i18n'
import i18n from 'i18next'
import { classroomApi } from '../features/classroom/api/classroom-api'
import type { ClassroomChatPage } from '../features/classroom/types'
import SessionChatPage from './SessionChatPage'

// 029 contracts/questions-ui.md "Other screens": the chat page opened from a question's source.

function page(pageNumber: number): ClassroomChatPage {
    return {
        items: [1, 2].map(index => ({
            id: `p${pageNumber}m${index}`,
            senderId: 's1',
            senderDisplayName: 'Ana',
            content: `Message ${pageNumber}.${index}`,
            sentAt: '2026-12-01T10:00:00Z',
        })),
        totalCount: 150,
        pageNumber,
        pageSize: 50,
        totalPages: 3,
    }
}

function renderPage(search = '') {
    return render(
        <QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
            <MemoryRouter initialEntries={[`/classrooms/r1/chat${search}`]}>
                <Routes><Route path="/classrooms/:classroomId/chat" element={<SessionChatPage />} /></Routes>
            </MemoryRouter>
        </QueryClientProvider>,
    )
}

describe('SessionChatPage', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        await i18n.changeLanguage('en')
        vi.spyOn(classroomApi, 'getClassroom').mockResolvedValue({
            id: 'r1',
            courseSessionId: 'x1',
            courseId: 'c1',
            courseTitle: 'APIs',
            sessionTitle: 'Week 3',
            startsAt: '2026-12-01T10:00:00Z',
            endsAt: '2026-12-01T11:00:00Z',
            classroomStatus: 'Closed',
            sessionStatus: 'Completed',
            createdAt: '2026-12-01T10:00:00Z',
            closedAt: '2026-12-01T11:00:00Z',
            isRecording: false,
            isModerator: false,
            isCourseTeacher: false,
        })
        // The API finds the page: every linked message here is on page 2.
        vi.spyOn(classroomApi, 'getClassroomMessages').mockImplementation(async (_, pageNumber, __, messageId) =>
            page(messageId ? 2 : pageNumber))
    })

    it('opens the page with the linked message, marks it and focuses it', async () => {
        renderPage('?message=p2m2')

        const linked = (await screen.findByText('Message 2.2')).closest('li')!
        expect(classroomApi.getClassroomMessages).toHaveBeenCalledWith('r1', 1, 50, 'p2m2')
        expect(linked).toHaveTextContent('Linked message')
        expect(linked).toHaveFocus()
        expect(screen.getByText('Message 2.1').closest('li')).not.toHaveTextContent('Linked message')
    })

    it('goes on from that page, and back to it without taking the focus', async () => {
        renderPage('?message=p2m2')
        await screen.findByText('Message 2.2')

        fireEvent.click(screen.getByRole('button', { name: 'Later' }))
        expect(await screen.findByText('Message 3.1')).toBeInTheDocument()
        expect(screen.queryByText('Linked message')).toBeNull()

        fireEvent.click(screen.getByRole('button', { name: 'Earlier' }))
        const linked = (await screen.findByText('Message 2.2')).closest('li')!
        expect(linked).toHaveTextContent('Linked message')
        expect(linked).not.toHaveFocus()
    })

    it('opens the first page without a link', async () => {
        renderPage()

        expect(await screen.findByText('Message 1.1')).toBeInTheDocument()
        expect(classroomApi.getClassroomMessages).toHaveBeenCalledWith('r1', 1, 50, null)
        expect(screen.queryByText('Linked message')).toBeNull()
    })
})
