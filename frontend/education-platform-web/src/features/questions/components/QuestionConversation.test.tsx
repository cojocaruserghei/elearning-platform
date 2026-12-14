import { fireEvent, screen, waitFor, within } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../../../i18n'
import i18n from 'i18next'
import { ApiError } from '../../../lib/api-client'
import { course, renderAt, stubApis } from '../../courses/components/enrolled/enrolled-test-utils'
import { coursesApi } from '../../courses/api/courses-api'
import type { CourseStatus } from '../../courses/types'
import { questionsApi } from '../api/questions-api'
import { conversation, message, question, questionsPage } from './question-test-utils'
import { QuestionsTab } from './QuestionsTab'
import { StudentQuestionsSection } from './StudentQuestionsSection'

// 029 T038, T045: contracts/questions-ui.md "Conversation", "Failures" and "Keyboard and screen readers".

const ana = { id: 's1', displayName: 'Ana Popescu', isEnrolled: true }
const asked = message('m1', { text: 'Why retry?\n\nAnd <b>when</b>?' })

const box = () => screen.getByRole('textbox', { name: 'Your reply' })
const messages = () => within(screen.getByRole('list', { name: 'Messages' })).getAllByRole('listitem')

function render(role: 'student' | 'teacher', status: CourseStatus = 'Published') {
    const Section = role === 'teacher' ? QuestionsTab : StudentQuestionsSection
    return renderAt(<Section course={course({ status })} />, '/courses/c1?tab=questions&question=q1')
}

const renderTab = (status?: CourseStatus) => render('teacher', status)

describe('QuestionConversation', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        await i18n.changeLanguage('en')
        stubApis()
        vi.spyOn(questionsApi, 'getMessages').mockResolvedValue(conversation([asked], { student: ana }))
    })

    it('shows the text as it was written, never as HTML', async () => {
        renderTab()

        const article = within(await screen.findByRole('article'))
        expect(article.getByText('Ana Popescu')).toBeInTheDocument()
        const text = article.getByText(/Why retry/)
        expect(text.textContent).toBe('Why retry?\n\nAnd <b>when</b>?')
        expect(text).toHaveClass('whitespace-pre-wrap')
    })

    it('replies once, shows and announces the reply, and keeps the focus in the empty box', async () => {
        const reply = message('m2', { isReply: true, isMine: true, authorName: 'Ion Rusu', text: 'Networks fail.' })
        const sendReply = vi.spyOn(questionsApi, 'sendReply').mockImplementation(async () => {
            const answered = { status: 'Answered', lastMessageId: 'm2', hasReply: true, student: ana } as const
            vi.mocked(questionsApi.getMessages).mockResolvedValue(conversation([asked, reply], answered))
            return { question: question(answered), message: reply }
        })
        renderTab()

        await screen.findByRole('article')
        expect(screen.queryByText(/New message from/)).toBeNull()
        fireEvent.change(box(), { target: { value: ' Networks fail. ' } })
        fireEvent.click(screen.getByRole('button', { name: 'Send reply' }))
        fireEvent.click(screen.getByRole('button', { name: /Send reply|Sending/ }))

        await waitFor(() => expect(messages()).toHaveLength(2))
        expect(messages()[1]).toHaveTextContent('Networks fail.')
        expect(screen.getByText('New message from Ion Rusu: Networks fail.')).toBeInTheDocument()
        expect(screen.getByText('Answered')).toBeInTheDocument()
        await waitFor(() => expect(box()).toHaveValue(''))
        expect(box()).toHaveFocus()
        expect(sendReply).toHaveBeenCalledTimes(1)
        expect(sendReply).toHaveBeenCalledWith('c1', 'q1', 'Networks fail.')
    })

    it('keeps the text after a failure and links the message to the box', async () => {
        vi.spyOn(questionsApi, 'sendReply')
            .mockRejectedValue(new ApiError('x', 409, { error: 'StudentNotEnrolled' }))
        renderTab()

        await screen.findByRole('article')
        fireEvent.change(box(), { target: { value: 'Networks fail.' } })
        fireEvent.click(screen.getByRole('button', { name: 'Send reply' }))

        expect(await screen.findByRole('alert')).toHaveTextContent("so this wasn't saved")
        expect(box()).toHaveValue('Networks fail.')
        expect(box()).toHaveAccessibleDescription(expect.stringContaining("so this wasn't saved"))
    })

    it('accepts up to 4,000 characters', async () => {
        renderTab()

        await screen.findByRole('article')
        fireEvent.change(box(), { target: { value: 'a'.repeat(4000) } })
        expect(screen.getByRole('button', { name: 'Send reply' })).toBeEnabled()
        fireEvent.change(box(), { target: { value: 'a'.repeat(4001) } })
        expect(screen.getByRole('button', { name: 'Send reply' })).toBeDisabled()
    })

    it('loads earlier messages above, without announcing them', async () => {
        vi.mocked(questionsApi.getMessages).mockImplementation(async (_course, _question, before) => before === 'm3'
            ? conversation([message('m1'), message('m2')], { student: ana })
            : conversation([message('m3'), message('m4')], { student: ana }, true))
        renderTab()

        fireEvent.click(await screen.findByRole('button', { name: 'Show earlier messages' }))

        await waitFor(() => expect(messages()).toHaveLength(4))
        expect(messages().map(item => /Text m\d/.exec(item.textContent)![0]))
            .toEqual(['Text m1', 'Text m2', 'Text m3', 'Text m4'])
        expect(screen.queryByRole('button', { name: 'Show earlier messages' })).toBeNull()
        expect(screen.queryByText(/New message from/)).toBeNull()
        await waitFor(() => expect(screen.getByRole('list', { name: 'Messages' })).toHaveFocus())
    })

    it('names people without a name by their part', async () => {
        vi.mocked(questionsApi.getMessages).mockResolvedValue(conversation([
            message('m1', { authorName: null }),
            message('m2', { authorName: null, isReply: true }),
        ], { student: { ...ana, displayName: null } }))
        renderTab()

        await waitFor(() => expect(messages()).toHaveLength(2))
        expect(messages()[0]).toHaveTextContent('A student')
        expect(messages()[1]).toHaveTextContent('Teacher')
    })

    it.each([
        ['Archived', true, /is archived/],
        ['Published', false, /no longer enrolled in this course, so you can't reply/],
    ] as const)('says why replying is off (%s, enrolled: %s)', async (status, isEnrolled, text) => {
        vi.mocked(questionsApi.getMessages).mockResolvedValue(
            conversation([asked], { student: { ...ana, isEnrolled } }))
        renderTab(status)

        expect(await screen.findByText(text)).toBeInTheDocument()
        expect(screen.queryByRole('textbox')).toBeNull()
    })

    it('shows the list and says so when the question is gone', async () => {
        vi.mocked(questionsApi.getMessages).mockRejectedValue(new ApiError('x', 404, { error: 'NotFound' }))
        vi.mocked(questionsApi.getQuestions).mockResolvedValue(
            questionsPage([question({ text: 'Another one', student: { ...ana, isEnrolled: false } })], { waitingCount: 0 }))
        renderTab()

        expect(await screen.findByRole('alert')).toHaveTextContent('This question is no longer available.')
        expect(await screen.findByRole('link', { name: /Ana Popescu.*No longer enrolled.*Another one/ })).toBeInTheDocument()
    })

    it.each([
        ['another-teacher', 'You no longer own this course.'],
        ['teacher', 'This question is no longer available.'],
    ])('after a 404 on sending reads the course again (teacher now: %s)', async (teacherId, text) => {
        vi.spyOn(questionsApi, 'sendReply').mockImplementation(() => {
            vi.mocked(questionsApi.getMessages).mockRejectedValue(new ApiError('x', 404, { error: 'NotFound' }))
            return Promise.reject(new ApiError('x', 404, { error: 'NotFound' }))
        })
        const getCourse = vi.spyOn(coursesApi, 'getCourseById').mockResolvedValue(course({ teacherId }))
        renderTab()

        await screen.findByRole('article')
        fireEvent.change(box(), { target: { value: 'Networks fail.' } })
        fireEvent.click(screen.getByRole('button', { name: 'Send reply' }))

        // The list takes the conversation's place, and the reason stays.
        expect(await screen.findByText('No questions yet')).toBeInTheDocument()
        expect(screen.getByText(text)).toBeInTheDocument()
        expect(getCourse).toHaveBeenCalledWith('c1')
    })

    it.each(['teacher', 'student'] as const)('lets the %s mark it resolved, with the newest message shown', async role => {
        const student = role === 'teacher' ? ana : null
        vi.mocked(questionsApi.getMessages).mockResolvedValue(conversation([asked, message('m2')], { student }))
        const resolve = vi.spyOn(questionsApi, 'resolveQuestion').mockImplementation(async () => {
            const resolved = { status: 'Resolved', student } as const
            vi.mocked(questionsApi.getMessages).mockResolvedValue(conversation([asked, message('m2')], resolved))
            return question(resolved)
        })
        render(role)

        fireEvent.click(await screen.findByRole('button', { name: 'Mark as resolved' }))

        expect(await screen.findByText('Resolved')).toBeInTheDocument()
        expect(screen.queryByRole('button', { name: 'Mark as resolved' })).toBeNull()
        expect(screen.getByText('A new message opens this question again.')).toBeInTheDocument()
        expect(screen.getByText('Question marked as resolved')).toBeInTheDocument()
        expect(screen.getByRole('list', { name: 'Messages' })).toHaveFocus()
        expect(resolve).toHaveBeenCalledExactlyOnceWith('c1', 'q1', 'm2')
    })

    it('shows a message that came meanwhile instead of resolving, and then resolves', async () => {
        const resolve = vi.spyOn(questionsApi, 'resolveQuestion').mockImplementationOnce(() => {
            vi.mocked(questionsApi.getMessages).mockResolvedValue(
                conversation([asked, message('m2', { text: 'One more thing' })], { student: ana }))
            return Promise.reject(new ApiError('x', 409, { error: 'NewMessage' }))
        }).mockResolvedValue(question({ status: 'Resolved', student: ana }))
        renderTab()

        fireEvent.click(await screen.findByRole('button', { name: 'Mark as resolved' }))

        expect(await screen.findByRole('alert')).toHaveTextContent('There is a new message')
        expect(messages()[1]).toHaveTextContent('One more thing')

        fireEvent.click(screen.getByRole('button', { name: 'Mark as resolved' }))
        await waitFor(() => expect(resolve).toHaveBeenLastCalledWith('c1', 'q1', 'm2'))
    })

    it('lets the student write again, up to 2,000 characters', async () => {
        vi.mocked(questionsApi.getMessages).mockResolvedValue(conversation([asked]))
        const followUp = vi.spyOn(questionsApi, 'sendFollowUp')
            .mockRejectedValue(new ApiError('x', 409, { error: 'TooManyInRow' }))
        render('student')

        const text = await screen.findByRole('textbox', { name: 'Your message' })
        const send = screen.getByRole('button', { name: 'Send message' })
        fireEvent.change(text, { target: { value: 'a'.repeat(2001) } })
        expect(send).toBeDisabled()
        fireEvent.change(text, { target: { value: 'And when?' } })
        fireEvent.click(send)

        expect(await screen.findByRole('alert')).toHaveTextContent(/20 messages in a row/)
        expect(text).toHaveValue('And when?')
        expect(followUp).toHaveBeenCalledExactlyOnceWith('c1', 'q1', 'And when?')
    })

    it('offers the student nothing to write in a course that is not published, but still resolving', async () => {
        vi.mocked(questionsApi.getMessages).mockResolvedValue(conversation([asked]))
        render('student', 'Draft')

        expect(await screen.findByRole('button', { name: 'Mark as resolved' })).toBeInTheDocument()
        expect(screen.getByText(/isn't published, so you can't write now/)).toBeInTheDocument()
        expect(screen.queryByRole('textbox')).toBeNull()
    })

    const reply = message('m2', { isReply: true, isMine: true, authorName: 'Ion Rusu', text: 'Networks fial.' })
    const answered = { status: 'Answered', hasReply: true, student: ana } as const

    it('lets the teacher correct only a reply of their own, and shows when', async () => {
        const others = message('m3', { isReply: true, authorName: 'Former Teacher', text: 'Old reply' })
        vi.mocked(questionsApi.getMessages).mockResolvedValue(conversation([asked, reply, others], answered))
        const corrected = { ...reply, text: 'Networks fail.', editedAt: '2026-12-02T09:30:00Z' }
        const correct = vi.spyOn(questionsApi, 'correctReply').mockImplementation(async () => {
            vi.mocked(questionsApi.getMessages).mockResolvedValue(conversation([asked, corrected, others], answered))
            return corrected
        })
        renderTab()

        // One button for three messages.
        fireEvent.click(await screen.findByRole('button', { name: 'Edit reply' }))
        const text = screen.getByRole('textbox', { name: 'Edit your reply' })
        expect(text).toHaveValue('Networks fial.')
        expect(text).toHaveFocus()
        fireEvent.change(text, { target: { value: ' Networks fail. ' } })
        fireEvent.click(screen.getByRole('button', { name: 'Save' }))

        await waitFor(() => expect(messages()[1]).toHaveTextContent(/Edited .*2026.*Networks fail\./))
        expect(screen.queryByRole('textbox', { name: 'Edit your reply' })).toBeNull()
        expect(screen.getByRole('button', { name: 'Edit reply' })).toHaveFocus()
        expect(screen.queryByText(/New message from/)).toBeNull()
        expect(correct).toHaveBeenCalledExactlyOnceWith('c1', 'q1', 'm2', 'Networks fail.')
    })

    it('keeps the corrected text after a failure, and drops it on cancel', async () => {
        vi.mocked(questionsApi.getMessages).mockResolvedValue(conversation([asked, reply], answered))
        vi.spyOn(questionsApi, 'correctReply').mockRejectedValue(new ApiError('x', 403, { error: 'NotYourReply' }))
        renderTab()

        fireEvent.click(await screen.findByRole('button', { name: 'Edit reply' }))
        fireEvent.change(screen.getByRole('textbox', { name: 'Edit your reply' }), { target: { value: 'New text' } })
        fireEvent.click(screen.getByRole('button', { name: 'Save' }))

        expect(await screen.findByRole('alert')).toHaveTextContent('Only the teacher who wrote this reply can edit it.')
        expect(screen.getByRole('textbox', { name: 'Edit your reply' })).toHaveValue('New text')

        fireEvent.click(screen.getByRole('button', { name: 'Cancel' }))
        expect(messages()[1]).toHaveTextContent('Networks fial.')
    })

    it('offers no correcting to the student, nor in an archived course', async () => {
        vi.mocked(questionsApi.getMessages).mockResolvedValue(
            conversation([{ ...asked, isMine: true }, { ...reply, isMine: false }], { ...answered, student: null }))
        const view = render('student')
        await waitFor(() => expect(messages()).toHaveLength(2))
        expect(screen.queryByRole('button', { name: 'Edit reply' })).toBeNull()
        view.unmount()

        vi.mocked(questionsApi.getMessages).mockResolvedValue(conversation([asked, reply], answered))
        renderTab('Archived')
        await waitFor(() => expect(messages()).toHaveLength(2))
        expect(screen.queryByRole('button', { name: 'Edit reply' })).toBeNull()
    })

    it('deletes a question without a reply after confirming, and goes back to the list', async () => {
        vi.mocked(questionsApi.getMessages).mockResolvedValue(conversation([asked]))
        const remove = vi.spyOn(questionsApi, 'deleteQuestion').mockResolvedValue(undefined)
        render('student')

        fireEvent.click(await screen.findByRole('button', { name: 'Delete question' }))
        const dialog = within(screen.getByRole('dialog', { name: 'Delete this question?' }))
        expect(remove).not.toHaveBeenCalled()
        const reads = vi.mocked(questionsApi.getMessages).mock.calls.length
        fireEvent.click(dialog.getByRole('button', { name: 'Delete' }))

        expect(await screen.findByText('Question deleted')).toBeInTheDocument()
        await waitFor(() => expect(screen.getByTestId('location').textContent).toBe('/courses/c1?tab=questions'))
        expect(screen.queryByText('This question is no longer available.')).toBeNull()
        expect(remove).toHaveBeenCalledExactlyOnceWith('c1', 'q1')
        expect(questionsApi.getMessages).toHaveBeenCalledTimes(reads)
    })

    it('says why when a reply came first, and then offers no deleting', async () => {
        vi.mocked(questionsApi.getMessages).mockResolvedValue(conversation([asked]))
        vi.spyOn(questionsApi, 'deleteQuestion').mockImplementation(() => {
            vi.mocked(questionsApi.getMessages).mockResolvedValue(
                conversation([asked, { ...reply, isMine: false }], { ...answered, student: null }))
            return Promise.reject(new ApiError('x', 409, { error: 'HasReply' }))
        })
        render('student')

        fireEvent.click(await screen.findByRole('button', { name: 'Delete question' }))
        const dialog = within(screen.getByRole('dialog'))
        fireEvent.click(dialog.getByRole('button', { name: 'Delete' }))

        expect(await dialog.findByRole('alert')).toHaveTextContent(/already replied/)
        await waitFor(() => expect(messages()).toHaveLength(2))
        expect(dialog.getByRole('button', { name: 'Delete' })).toBeDisabled()
        fireEvent.click(dialog.getByRole('button', { name: 'Cancel' }))
        expect(screen.queryByRole('button', { name: 'Delete question' })).toBeNull()
    })

    it('says why when a reply arrives while the dialog is open', async () => {
        vi.mocked(questionsApi.getMessages).mockResolvedValue(conversation([asked]))
        render('student')
        fireEvent.click(await screen.findByRole('button', { name: 'Delete question' }))

        vi.mocked(questionsApi.getMessages).mockResolvedValue(
            conversation([asked, { ...reply, isMine: false }], { ...answered, student: null }))
        // Reads the conversation again, as the notification does.
        fireEvent(window, new Event('visibilitychange'))

        const dialog = within(screen.getByRole('dialog'))
        expect(await dialog.findByRole('alert')).toHaveTextContent(/already replied/)
        expect(dialog.getByRole('button', { name: 'Delete' })).toBeDisabled()
    })

    it('offers the teacher no deleting', async () => {
        renderTab()

        expect(await screen.findByRole('button', { name: 'Mark as resolved' })).toBeInTheDocument()
        expect(screen.queryByRole('button', { name: 'Delete question' })).toBeNull()
    })

    it('goes back to the list', async () => {
        renderTab()

        fireEvent.click(await screen.findByRole('link', { name: /All questions/ }))

        expect(screen.getByTestId('location').textContent).toBe('/courses/c1?tab=questions')
        expect(await screen.findByText('No questions yet')).toBeInTheDocument()
    })
})
