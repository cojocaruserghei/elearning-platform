import { fireEvent, screen, within } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../../../../i18n'
import i18n from 'i18next'
import type { CourseCounts } from '../../enrolled-course'
import { EnrolledCourseTabs } from './EnrolledCourseTabs'
import { course, material, recording, renderAt, session, stubApis } from './enrolled-test-utils'

// 021 T018: contracts/ui.md "EnrolledCourseTabs", FR-006–FR-010, research R2, R3.

const loaded: CourseCounts = { sessions: 2, materials: 1, readyRecordings: 1, recordings: 2, faq: 3, questions: 4 }
const unknown: CourseCounts = { sessions: null, materials: null, readyRecordings: null, recordings: null, faq: null, questions: null }

function stub() {
    stubApis({
        sessions: [session('a', 'Completed', '2026-12-01T10:00:00Z', { classroomId: 'room', hasChat: true })],
        materials: [material('m1', 'Checklist.docx', '2026-12-07T10:00:00Z')],
        recordings: [recording('r1', 'Ready', '2026-12-01T10:00:00Z'), recording('r2', 'Processing', '2026-12-02T10:00:00Z')],
        faq: 3,
        questions: 4,
    })
}

const selectedTab = () => screen.getByRole('tab', { selected: true })
const location = () => screen.getByTestId('location').textContent

describe('EnrolledCourseTabs', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        await i18n.changeLanguage('en')
        stub()
    })

    it('opens on Overview with the sessions and View chat', async () => {
        renderAt(<EnrolledCourseTabs course={course()} counts={loaded} />)

        expect(selectedTab()).toHaveTextContent('Overview')
        expect(await screen.findByText('Session a')).toBeInTheDocument()
        expect(screen.getByRole('link', { name: 'View the chat of Session a' })).toBeInTheDocument()
        expect(location()).toBe('/courses/c1')
    })

    it.each([
        ['materials', 'Materials', 'Checklist.docx'],
        ['recordings', 'Recordings', 'Recording r1'],
        ['faq', 'FAQ', 'Question 1?'],
        ['questions', 'Questions', 'Asked 1'],
    ])('opens ?tab=%s on its tab', async (value, name, content) => {
        renderAt(<EnrolledCourseTabs course={course()} counts={loaded} />, `/courses/c1?tab=${value}`)

        expect(selectedTab()).toHaveTextContent(name)
        expect(await screen.findByText(content)).toBeInTheDocument()
    })

    it.each(['sessions', 'bogus'])('reads ?tab=%s as Overview', value => {
        renderAt(<EnrolledCourseTabs course={course()} counts={loaded} />, `/courses/c1?tab=${value}`)

        expect(selectedTab()).toHaveTextContent('Overview')
    })

    it('writes the tab to the address, and removes it for Overview', () => {
        renderAt(<EnrolledCourseTabs course={course()} counts={loaded} />)

        fireEvent.click(screen.getByRole('tab', { name: /Recordings/ }))
        expect(location()).toBe('/courses/c1?tab=recordings')

        fireEvent.click(screen.getByRole('tab', { name: /Overview/ }))
        expect(location()).toBe('/courses/c1')
    })

    it('closes the open question when another tab is chosen', () => {
        renderAt(<EnrolledCourseTabs course={course()} counts={loaded} />, '/courses/c1?tab=questions&question=q1')

        expect(selectedTab()).toHaveTextContent('Questions')
        fireEvent.click(screen.getByRole('tab', { name: /FAQ/ }))
        expect(location()).toBe('/courses/c1?tab=faq')
    })

    it('shows the counts once loaded, and none before', () => {
        const { unmount } = renderAt(<EnrolledCourseTabs course={course()} counts={loaded} />)

        expect(within(screen.getByRole('tab', { name: /Materials/ })).getByText('1')).toBeInTheDocument()
        expect(within(screen.getByRole('tab', { name: /Recordings/ })).getByText('2')).toBeInTheDocument()
        expect(within(screen.getByRole('tab', { name: /FAQ/ })).getByText('3')).toBeInTheDocument()
        expect(within(screen.getByRole('tab', { name: /Questions/ })).getByText('4')).toBeInTheDocument()
        unmount()

        renderAt(<EnrolledCourseTabs course={course()} counts={unknown} />)
        expect(screen.getByRole('tab', { name: /Materials/ }).textContent).toBe('Materials')
    })

    it('links tabs and panel for assistive technology and moves with the keyboard', () => {
        renderAt(<EnrolledCourseTabs course={course()} counts={loaded} />)

        expect(screen.getByRole('tablist', { name: 'Course content' })).toBeInTheDocument()
        const overview = screen.getByRole('tab', { name: /Overview/ })
        expect(overview).toHaveAttribute('aria-controls', 'enrolled-panel-overview')
        expect(screen.getByRole('tabpanel')).toHaveAttribute('aria-labelledby', 'enrolled-tab-overview')
        // A tab never points at a panel that is not in the page.
        expect(screen.getByRole('tab', { name: /FAQ/ })).not.toHaveAttribute('aria-controls')

        fireEvent.keyDown(overview, { key: 'End' })
        expect(selectedTab()).toHaveTextContent('Questions')
        expect(document.activeElement).toBe(selectedTab())
        expect(screen.getByRole('tab', { name: /Overview/ })).toHaveAttribute('tabindex', '-1')
    })
})
