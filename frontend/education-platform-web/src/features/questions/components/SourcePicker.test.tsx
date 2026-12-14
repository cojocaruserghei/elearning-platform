import { fireEvent, screen, waitFor, within } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../../../i18n'
import i18n from 'i18next'
import { ApiError } from '../../../lib/api-client'
import { classroomApi } from '../../classroom/api/classroom-api'
import { course, material, recording, renderAt, session, stubApis } from '../../courses/components/enrolled/enrolled-test-utils'
import { questionsApi } from '../api/questions-api'
import { question } from './question-test-utils'
import { StudentQuestionsSection } from './StudentQuestionsSection'

// 029 T060: contracts/questions-ui.md "Student: ask form" items 2 and 4, in the form it belongs to.

const START = '2026-12-01T10:00:00Z'
const box = () => screen.getByRole('textbox', { name: 'Your question' })
const kind = () => screen.getByRole('combobox', { name: 'What is it about? (optional)' })
const send = () => fireEvent.click(screen.getByRole('button', { name: 'Send question' }))
const choose = (element: HTMLElement, value: string) => fireEvent.change(element, { target: { value } })
const valuesOf = (element: HTMLElement) =>
    within(element).getAllByRole('option').map(option => (option as HTMLOptionElement).value)

function openForm() {
    renderAt(<StudentQuestionsSection course={course()} />, '/courses/c1?tab=questions')
    fireEvent.click(screen.getByRole('button', { name: 'Ask a question' }))
    choose(box(), 'Why?')
}

describe('SourcePicker', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        await i18n.changeLanguage('en')
        stubApis({
            recordings: [recording('r1', 'Ready', START, 600), recording('r2', 'Processing', START)],
            materials: [material('m1', 'notes.pdf', START), { ...material('m2', 'new.pdf', START), scanStatus: 'Pending' }],
            faq: 2,
            sessions: [
                session('x1', 'Completed', START, { classroomId: 'room1', hasChat: true }),
                session('x2', 'Completed', START, { classroomId: 'room2', hasChat: false }),
            ],
        })
        vi.spyOn(questionsApi, 'askQuestion').mockResolvedValue(question())
    })

    it('sends a recording with its time', async () => {
        openForm()
        choose(kind(), 'Recording')

        const item = await screen.findByRole('combobox', { name: 'Recording' })
        expect(valuesOf(item)).toEqual(['', 'r1'])
        expect(screen.queryByRole('textbox', { name: /Time/ })).toBeNull()
        choose(item, 'r1')
        const time = screen.getByRole('textbox', { name: 'Time (optional)' })
        expect(time).toHaveAccessibleDescription(/10:00 long/)
        choose(time, '1:30')
        send()

        await waitFor(() => expect(questionsApi.askQuestion)
            .toHaveBeenCalledWith('c1', 'Why?', { kind: 'Recording', itemId: 'r1', timeSeconds: 90 }))
    })

    it.each([
        ['10:01', 'This time is after the end of the recording.'],
        ['90', 'Enter the time like 12:40 or 1:02:30.'],
    ])('refuses the time %s before sending', async (value, text) => {
        openForm()
        choose(kind(), 'Recording')
        choose(await screen.findByRole('combobox', { name: 'Recording' }), 'r1')
        const time = screen.getByRole('textbox', { name: 'Time (optional)' })
        choose(time, value)
        send()

        expect(screen.getByRole('alert')).toHaveTextContent(text)
        expect(time).toBeInvalid()
        expect(time).toHaveFocus()
        expect(time).toHaveAccessibleDescription(expect.stringContaining(text))
        expect(questionsApi.askQuestion).not.toHaveBeenCalled()

        choose(time, '1:30')
        expect(screen.queryByRole('alert')).toBeNull()
    })

    it.each([
        ['Document', 'Document', ['', 'm1']],
        ['Faq', 'FAQ entry', ['', 'f0', 'f1']],
    ])('sends a %s', async (value, name, values) => {
        openForm()
        choose(kind(), value)
        const item = await screen.findByRole('combobox', { name })
        expect(valuesOf(item)).toEqual(values)
        choose(item, values.at(-1)!)
        send()

        await waitFor(() => expect(questionsApi.askQuestion)
            .toHaveBeenCalledWith('c1', 'Why?', { kind: value, itemId: values.at(-1) }))
    })

    it('sends a chat message chosen on a later page, and keeps it while paging', async () => {
        vi.spyOn(classroomApi, 'getClassroomMessages').mockImplementation(async (_, pageNumber) => ({
            items: [
                { id: `c${pageNumber}`, senderId: 's', senderDisplayName: 'Ana', content: `Hi ${pageNumber}`, sentAt: START },
                { id: `gone${pageNumber}`, senderId: 's', senderDisplayName: 'Ion', content: '', sentAt: START, sharedMaterial: null },
            ],
            totalCount: 40,
            pageNumber,
            pageSize: 20,
            totalPages: 2,
        }))
        openForm()
        choose(kind(), 'ChatMessage')
        const sessions = await screen.findByRole('combobox', { name: 'Class session' })
        expect(valuesOf(sessions)).toEqual(['', 'room1'])
        choose(sessions, 'room1')

        // A message whose only document is gone can't be chosen.
        expect(await screen.findAllByRole('radio')).toHaveLength(1)
        send()
        expect(screen.getByRole('alert')).toHaveTextContent('Choose an item')
        expect(screen.getByRole('radiogroup', { name: 'Message' })).toHaveFocus()

        fireEvent.click(screen.getByRole('button', { name: 'Later' }))
        fireEvent.click(await screen.findByRole('radio', { name: /Hi 2/ }))
        fireEvent.click(screen.getByRole('button', { name: 'Earlier' }))
        expect(await screen.findByRole('radio', { name: /Hi 1/ })).not.toBeChecked()
        expect(screen.getByText('Chosen: Ana: Hi 2')).toBeInTheDocument()
        send()

        await waitFor(() => expect(questionsApi.askQuestion)
            .toHaveBeenCalledWith('c1', 'Why?', { kind: 'ChatMessage', itemId: 'c2' }))
    })

    it('asks for the item of a chosen kind, and can be removed', async () => {
        openForm()
        choose(kind(), 'Document')
        const item = await screen.findByRole('combobox', { name: 'Document' })
        send()

        expect(screen.getByRole('alert')).toHaveTextContent('Choose an item')
        expect(item).toHaveFocus()
        expect(questionsApi.askQuestion).not.toHaveBeenCalled()

        choose(kind(), '')
        expect(screen.queryByRole('combobox', { name: 'Document' })).toBeNull()
        send()
        await waitFor(() => expect(questionsApi.askQuestion).toHaveBeenCalledWith('c1', 'Why?', null))
    })

    it('shows a kind without items as not available', async () => {
        stubApis({ faq: 1 })
        openForm()

        expect(await within(kind()).findByRole('option', { name: 'Document (none available)' })).toBeDisabled()
        expect(within(kind()).getByRole('option', { name: 'Recording (none available)' })).toBeDisabled()
        expect(within(kind()).getByRole('option', { name: 'Chat message (none available)' })).toBeDisabled()
        expect(within(kind()).getByRole('option', { name: 'FAQ entry' })).toBeEnabled()
    })

    it('can load a list again after an error', async () => {
        stubApis({ faq: 'error' })
        openForm()
        choose(kind(), 'Faq')

        expect(await screen.findByRole('alert')).toHaveTextContent("We couldn't load this list.")
        stubApis({ faq: 1 })
        fireEvent.click(screen.getByRole('button', { name: 'Try again' }))
        expect(await screen.findByRole('combobox', { name: 'FAQ entry' })).toBeInTheDocument()
    })

    it('points at the source when the API refuses it, and keeps the text and the source', async () => {
        vi.mocked(questionsApi.askQuestion).mockRejectedValue(new ApiError('x', 400, { error: 'InvalidSource' }))
        openForm()
        choose(kind(), 'Document')
        const item = await screen.findByRole('combobox', { name: 'Document' })
        choose(item, 'm1')
        send()

        expect(await screen.findByRole('alert')).toHaveTextContent('no longer be used')
        expect(item).toBeInvalid()
        expect(item).toHaveValue('m1')
        await waitFor(() => expect(item).toHaveFocus())
        expect(box()).toHaveValue('Why?')
        expect(box()).toBeValid()
    })
})
