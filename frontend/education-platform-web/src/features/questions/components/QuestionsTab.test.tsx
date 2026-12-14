import { fireEvent, screen } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../../../i18n'
import i18n from 'i18next'
import { course, renderAt, stubApis } from '../../courses/components/enrolled/enrolled-test-utils'
import { questionsApi } from '../api/questions-api'
import { question, questionsPage } from './question-test-utils'
import { QuestionsTab } from './QuestionsTab'

// 029 T071: contracts/questions-ui.md "Teacher: list".

const filter = (name: string) => screen.getByRole('button', { name })

describe('QuestionsTab filter', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        await i18n.changeLanguage('en')
        stubApis()
    })

    it('starts with all questions, and then asks the API for one state, from page 1', async () => {
        const get = vi.spyOn(questionsApi, 'getQuestions').mockImplementation(async (_course, pageNumber, _size, status) =>
            questionsPage(
                [question({ text: `${status ?? 'Any'} question, page ${pageNumber}` })],
                { pageNumber, totalPages: 2, waitingCount: 1 }))
        renderAt(<QuestionsTab course={course()} />, '/courses/c1?tab=questions')

        expect(await screen.findByText('Any question, page 1')).toBeInTheDocument()
        expect(filter('All')).toHaveAttribute('aria-pressed', 'true')
        fireEvent.click(screen.getByRole('button', { name: 'Next' }))
        expect(await screen.findByText('Any question, page 2')).toBeInTheDocument()

        fireEvent.click(filter('Answered'))

        expect(await screen.findByText('Answered question, page 1')).toBeInTheDocument()
        expect(filter('Answered')).toHaveAttribute('aria-pressed', 'true')
        expect(filter('All')).toHaveAttribute('aria-pressed', 'false')
        expect(get).toHaveBeenLastCalledWith('c1', 1, 20, 'Answered')
    })

    it.each([
        ['All', 'No questions yet'],
        ['Waiting', 'No questions are waiting for an answer'],
        ['Answered', 'No answered questions'],
        ['Resolved', 'No resolved questions'],
    ])('says what is missing with %s', async (name, text) => {
        vi.spyOn(questionsApi, 'getQuestions').mockResolvedValue(questionsPage([], { waitingCount: 0 }))
        renderAt(<QuestionsTab course={course()} />, '/courses/c1?tab=questions')

        fireEvent.click(filter(name))

        expect(await screen.findByText(text)).toBeInTheDocument()
    })
})
