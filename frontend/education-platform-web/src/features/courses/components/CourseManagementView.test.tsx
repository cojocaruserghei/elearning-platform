import { fireEvent, screen, waitFor } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../../../i18n'
import i18n from 'i18next'
import { questionsApi } from '../../questions/api/questions-api'
import { question, questionsPage } from '../../questions/components/question-test-utils'
import { CourseManagementView } from './CourseManagementView'
import { course, renderAt, stubApis } from './enrolled/enrolled-test-utils'

// 029 T037, T042: contracts/questions-ui.md "Where the tab is", FR-016.

const teacher = { id: 'teacher', isAdmin: false, isTeacher: true }
const questionsTab = () => screen.queryByRole('tab', { name: /Questions/ })
const selectedTab = () => screen.getByRole('tab', { selected: true })

describe('the Questions tab of the management view', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        await i18n.changeLanguage('en')
        stubApis()
        vi.mocked(questionsApi.getQuestions).mockResolvedValue(questionsPage([question()], { waitingCount: 3 }))
    })

    it('comes after FAQ for the teacher, with the number waiting', async () => {
        renderAt(<CourseManagementView course={course()} viewer={teacher} />, '/courses/c1?tab=questions')

        await waitFor(() => expect(questionsTab()).toHaveAccessibleName('Questions 3 waiting'))
        const names = screen.getAllByRole('tab').map(tab => tab.id)
        expect(names.indexOf('course-tab-questions')).toBe(names.indexOf('course-tab-faq') + 1)
        expect(selectedTab()).toBe(questionsTab())
        expect(await screen.findByText('Why retry?')).toBeInTheDocument()
    })

    it('hides the number when nobody waits', async () => {
        vi.mocked(questionsApi.getQuestions).mockResolvedValue(questionsPage([], { waitingCount: 0 }))
        renderAt(<CourseManagementView course={course()} viewer={teacher} />, '/courses/c1?tab=questions')

        expect(await screen.findByText('No questions yet')).toBeInTheDocument()
        expect(questionsTab()).toHaveAccessibleName('Questions')
    })

    it('is there for an Admin who is the course\'s teacher', () => {
        renderAt(
            <CourseManagementView course={course()} viewer={{ ...teacher, isAdmin: true }} />,
            '/courses/c1?tab=questions',
        )

        expect(selectedTab()).toBe(questionsTab())
    })

    it.each([
        ['an Admin', { id: 'admin', isAdmin: true, isTeacher: false }],
        ['an Admin who teaches other courses', { id: 'admin', isAdmin: true, isTeacher: true }],
        ['the owner without the Teacher role', { id: 'teacher', isAdmin: true, isTeacher: false }],
    ])('is not there for %s, and no question is requested', (_, viewer) => {
        renderAt(<CourseManagementView course={course()} viewer={viewer} />, '/courses/c1?tab=questions&question=q1')

        expect(questionsTab()).toBeNull()
        expect(selectedTab()).toHaveTextContent('Details')
        expect(questionsApi.getQuestions).not.toHaveBeenCalled()
        expect(questionsApi.getMessages).not.toHaveBeenCalled()
    })

    it('drops the open question when another tab is chosen', () => {
        renderAt(<CourseManagementView course={course()} viewer={teacher} />, '/courses/c1?tab=questions&question=q1')

        fireEvent.click(screen.getByRole('tab', { name: 'FAQ' }))

        expect(screen.getByTestId('location').textContent).toBe('/courses/c1?tab=faq')
    })
})
