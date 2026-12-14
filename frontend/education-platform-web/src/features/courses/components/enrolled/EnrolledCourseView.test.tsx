import { screen, waitFor } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../../../../i18n'
import i18n from 'i18next'
import { EnrolledCourseView } from './EnrolledCourseView'
import { course, material, recording, renderAt, session, stubApis } from './enrolled-test-utils'

// 021 T010: header counts (data-model.md CourseCounts), About this course, the side column.

describe('EnrolledCourseView', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        await i18n.changeLanguage('en')
    })

    it('shows the title, the status and the counts, with Ready recordings only', async () => {
        stubApis({
            sessions: [session('a', 'Completed', '2026-12-01T10:00:00Z'), session('b', 'Scheduled', '2026-12-10T10:00:00Z')],
            materials: [material('m1', 'Checklist.docx', '2026-12-07T10:00:00Z')],
            recordings: [recording('r1', 'Ready', '2026-12-01T10:00:00Z'), recording('r2', 'Processing', '2026-12-02T10:00:00Z')],
            faq: 3,
        })

        renderAt(<EnrolledCourseView course={course()} />)

        expect(screen.getByRole('heading', { name: 'Production-Ready APIs' })).toBeInTheDocument()
        expect(screen.getByText('Published')).toBeInTheDocument()

        const counts = await screen.findByTestId('course-counts')
        await waitFor(() => expect(counts).toHaveTextContent('2 sessions'))
        await waitFor(() => expect(counts).toHaveTextContent('1 material'))
        await waitFor(() => expect(counts).toHaveTextContent('1 recording'))
        expect(counts).not.toHaveTextContent('2 recordings')
    })

    it('hides a count whose part failed to load', async () => {
        stubApis({ sessions: [session('a', 'Scheduled', '2026-12-10T10:00:00Z')], recordings: 'error' })

        renderAt(<EnrolledCourseView course={course()} />)

        const counts = await screen.findByTestId('course-counts')
        await waitFor(() => expect(counts).toHaveTextContent('1 session'))
        await waitFor(() => expect(counts).toHaveTextContent('0 materials'))
        expect(counts).not.toHaveTextContent('recording')
    })

    it("shows the total of the student's questions on their tab, or no number after an error", async () => {
        stubApis({ questions: 2 })
        const { unmount } = renderAt(<EnrolledCourseView course={course()} />)
        await waitFor(() => expect(screen.getByRole('tab', { name: /Questions/ })).toHaveTextContent('Questions2'))
        unmount()

        stubApis({ questions: 'error', faq: 1 })
        renderAt(<EnrolledCourseView course={course()} />)
        await waitFor(() => expect(screen.getByRole('tab', { name: /FAQ/ })).toHaveTextContent('FAQ1'))
        expect(screen.getByRole('tab', { name: /Questions/ }).textContent).toBe('Questions')
    })

    it('shows the description, or says there is none', async () => {
        stubApis()

        const { unmount } = renderAt(<EnrolledCourseView course={course()} />)
        expect(screen.getByText('Eight safeguards that make an API safe to ship.')).toBeInTheDocument()
        unmount()

        renderAt(<EnrolledCourseView course={course({ description: null })} />)
        expect(screen.getByText('No description provided')).toBeInTheDocument()
    })

    it('opens the tab a link names', async () => {
        stubApis({ recordings: [recording('r1', 'Ready', '2026-12-01T10:00:00Z')] })

        renderAt(<EnrolledCourseView course={course()} />, '/courses/c1?tab=recordings')

        expect(screen.getByRole('tab', { selected: true })).toHaveTextContent('Recordings')
        expect(await screen.findByText('Recording r1')).toBeInTheDocument()
    })

    it('shows the cover placeholder without a cover, and Active enrollment', () => {
        stubApis()

        const { container } = renderAt(<EnrolledCourseView course={course({ coverUrl: null, coverBannerUrl: null })} />)

        expect(container.querySelector('img')).toBeNull()
        expect(screen.getByTestId('cover-placeholder')).toBeInTheDocument()
        expect(screen.getByText('Active enrollment')).toBeInTheDocument()
    })
})
