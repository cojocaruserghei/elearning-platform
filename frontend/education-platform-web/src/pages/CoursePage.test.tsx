import { render, screen } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../i18n'
import i18n from 'i18next'
import type { CourseViewer } from '../features/courses/course-actions'
import type { Course } from '../features/courses/types'
import { CoursePage } from './CoursePage'

// 019 FR-002, FR-009, T052: only the owner or an Admin gets the management view, where the cover editor
// lives (CourseDetailsTab), with the banner above it. 021 research R6: the student view draws its own cover
// (the banner, or the side-column cover for an Active enrollment; CourseStudentView.test.tsx).

const state = vi.hoisted(() => ({ course: null as Course | null, viewer: null as CourseViewer | null }))

vi.mock('../features/courses/hooks/use-courses', () => ({
    useCourse: () => ({ data: state.course, isLoading: false, isError: false, error: null, refetch: vi.fn() }),
}))
vi.mock('../features/courses/hooks/use-course-viewer', () => ({
    useCourseViewer: () => ({ viewer: state.viewer, isLoading: false, isError: false }),
}))
vi.mock('../features/courses/components/CourseManagementView', () => ({
    CourseManagementView: () => <div>management view</div>,
}))
vi.mock('../features/courses/components/CourseStudentView', () => ({
    CourseStudentView: () => <div>student view</div>,
}))

function course(): Course {
    return {
        id: 'c1',
        title: 'Statistics',
        description: null,
        teacherId: 'teacher',
        status: 'Published',
        createdAt: '2026-12-01T10:00:00Z',
        updatedAt: '2026-12-01T10:00:00Z',
        coverUrl: '/api/public/course-covers/c1/v1/card',
        coverBannerUrl: '/api/public/course-covers/c1/v1/banner',
    }
}

function renderPage() {
    return render(
        <MemoryRouter initialEntries={['/courses/c1']}>
            <Routes><Route path="/courses/:id" element={<CoursePage />} /></Routes>
        </MemoryRouter>,
    )
}

describe('CoursePage cover', () => {
    beforeEach(async () => {
        state.course = course()
        await i18n.changeLanguage('en')
    })

    it('leaves the cover to the student view for a Student', () => {
        state.viewer = { id: 'student', isAdmin: false }
        const { container } = renderPage()

        expect(container.querySelector('img')).toBeNull()
        expect(screen.getByText('student view')).toBeInTheDocument()
        expect(screen.queryByText('management view')).not.toBeInTheDocument()
    })

    it('shows an Admin who does not own the course the banner and the management view', () => {
        state.viewer = { id: 'admin', isAdmin: true }
        const { container } = renderPage()

        expect(container.querySelector('img')?.getAttribute('src')).toMatch(/\/v1\/banner$/)
        expect(screen.getByText('management view')).toBeInTheDocument()
    })

    it('shows the placeholder banner without a cover', () => {
        state.viewer = { id: 'teacher', isAdmin: false }
        state.course = { ...course(), coverUrl: null, coverBannerUrl: null }
        const { container } = renderPage()

        expect(container.querySelector('img')).toBeNull()
        expect(screen.getByTestId('cover-placeholder')).toHaveTextContent('S')
    })
})
