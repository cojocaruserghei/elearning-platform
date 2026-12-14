import { fireEvent, screen, waitFor } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../../../i18n'
import i18n from 'i18next'
import { ApiError } from '../../../lib/api-client'
import { course, enrollment, renderAt, stubApis } from '../../courses/components/enrolled/enrolled-test-utils'
import { enrollmentsApi } from '../../enrollments/api/enrollments-api'
import { questionsApi } from '../api/questions-api'
import { message, conversation, question, questionsPage } from './question-test-utils'
import { StudentQuestionsSection } from './StudentQuestionsSection'

// 029 T038, T044, T045: contracts/questions-ui.md "Student: list", "Student: ask form" and "Failures".

const box = () => screen.getByRole('textbox', { name: 'Your question' })
const send = () => screen.getByRole('button', { name: 'Send question' })

function openForm(status: 'Published' | 'Draft' | 'Archived' = 'Published') {
    renderAt(<StudentQuestionsSection course={course({ status })} />, '/courses/c1?tab=questions')
    fireEvent.click(screen.getByRole('button', { name: 'Ask a question' }))
}

describe('asking a question', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        await i18n.changeLanguage('en')
        stubApis()
    })

    it('sends the trimmed text once and opens the new conversation', async () => {
        const ask = vi.spyOn(questionsApi, 'askQuestion').mockResolvedValue(question({ id: 'q9' }))
        vi.spyOn(questionsApi, 'getMessages').mockResolvedValue(conversation([message('m1', { text: 'Why retry?' })]))
        openForm()

        expect(box()).toHaveFocus()
        fireEvent.change(box(), { target: { value: '  Why retry?  ' } })
        fireEvent.click(send())
        fireEvent.click(screen.getByRole('button', { name: /Send question|Sending/ }))

        expect(await screen.findByRole('article')).toHaveTextContent('Why retry?')
        expect(ask).toHaveBeenCalledTimes(1)
        expect(ask).toHaveBeenCalledWith('c1', 'Why retry?', null)
        expect(screen.getByTestId('location')).toHaveTextContent('/courses/c1?tab=questions&question=q9')
        // The form is gone, so the focus moves to the conversation.
        expect(screen.getByRole('heading', { name: 'Question' })).toHaveFocus()
    })

    it('cannot send an empty or too long text', () => {
        openForm()
        expect(send()).toBeDisabled()

        fireEvent.change(box(), { target: { value: '   ' } })
        expect(send()).toBeDisabled()

        fireEvent.change(box(), { target: { value: 'a'.repeat(2000) } })
        expect(send()).toBeEnabled()

        fireEvent.change(box(), { target: { value: 'a'.repeat(2001) } })
        expect(send()).toBeDisabled()
        expect(box()).toBeInvalid()
    })

    it.each([
        [403, 'NotEnrolled', "You're no longer enrolled in this course."],
        [409, 'TooManyWaiting', /already have 20 questions waiting/],
        [500, undefined, 'An unexpected error occurred.'],
    ])('keeps the text after a %s and links the message to the box', async (status, error, text) => {
        vi.spyOn(questionsApi, 'askQuestion').mockRejectedValue(new ApiError('x', status, { error }))
        openForm()

        fireEvent.change(box(), { target: { value: 'Why retry?' } })
        fireEvent.click(send())

        expect(await screen.findByRole('alert')).toHaveTextContent(text)
        expect(box()).toHaveValue('Why retry?')
        expect(box()).toBeInvalid()
        expect(box()).toHaveAccessibleDescription(expect.stringMatching(text))
        await waitFor(() => expect(box()).toHaveFocus())
    })

    it('says who can read the question', () => {
        openForm()

        expect(box()).toHaveAccessibleDescription(
            expect.stringContaining("Only you and this course's teacher can read this."))
        expect(screen.getByText(/Other students and administrators can't\./)).toBeInTheDocument()
    })

    it('after a 404 reads the enrollment again and says it ended', async () => {
        vi.spyOn(questionsApi, 'askQuestion').mockRejectedValue(new ApiError('x', 404, { error: 'NotFound' }))
        vi.spyOn(enrollmentsApi, 'getMyCourseEnrollment').mockResolvedValue(enrollment('Withdrawn'))
        openForm()

        fireEvent.change(box(), { target: { value: 'Why retry?' } })
        fireEvent.click(send())

        expect(await screen.findByText("You're no longer enrolled in this course.")).toBeInTheDocument()
    })

    it.each([
        ['Draft', /isn't published/],
        ['Archived', /is archived/],
    ] as const)('says why asking is off in a %s course', (status, text) => {
        renderAt(<StudentQuestionsSection course={course({ status })} />, '/courses/c1?tab=questions')

        expect(screen.getByText(text)).toBeInTheDocument()
        expect(screen.queryByRole('button', { name: 'Ask a question' })).toBeNull()
    })
})

describe("the student's list", () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        await i18n.changeLanguage('en')
        stubApis()
    })

    it('says when it is empty', async () => {
        renderAt(<StudentQuestionsSection course={course()} />)

        expect(await screen.findByText("You haven't asked anything in this course yet")).toBeInTheDocument()
    })

    it('shows each question with its state and opens it', async () => {
        vi.mocked(questionsApi.getQuestions).mockResolvedValue(
            questionsPage([question(), question({ id: 'q2', text: 'And timeouts?', status: 'Answered' })]))
        vi.spyOn(questionsApi, 'getMessages').mockResolvedValue(conversation([message('m1')]))
        renderAt(<StudentQuestionsSection course={course()} />, '/courses/c1?tab=questions')

        expect(await screen.findByRole('link', { name: /Why retry\?.*Waiting/ })).toBeInTheDocument()
        fireEvent.click(screen.getByRole('link', { name: /And timeouts\?.*Answered/ }))

        expect(screen.getByTestId('location')).toHaveTextContent('?tab=questions&question=q2')
        expect(await screen.findByText('Text m1')).toBeInTheDocument()
        // The student writes follow-ups here, never replies.
        expect(screen.queryByRole('textbox', { name: 'Your reply' })).toBeNull()
    })

    it('can be loaded again after an error', async () => {
        vi.mocked(questionsApi.getQuestions).mockRejectedValue(new ApiError('x', 404))
        renderAt(<StudentQuestionsSection course={course()} />)

        expect(await screen.findByText("We couldn't load the questions.")).toBeInTheDocument()
        vi.mocked(questionsApi.getQuestions).mockResolvedValue(questionsPage([question()]))
        fireEvent.click(screen.getByRole('button', { name: 'Try again' }))

        expect(await screen.findByText('Why retry?')).toBeInTheDocument()
    })
})
