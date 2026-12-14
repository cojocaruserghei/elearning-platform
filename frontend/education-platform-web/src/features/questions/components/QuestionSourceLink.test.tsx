import { fireEvent, screen, waitFor } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import '../../../i18n'
import i18n from 'i18next'
import { course, renderAt, stubApis } from '../../courses/components/enrolled/enrolled-test-utils'
import { materialsApi } from '../../materials/api/materials-api'
import { questionsApi } from '../api/questions-api'
import type { QuestionSource } from '../types'
import { question, questionsPage } from './question-test-utils'
import { QuestionSourceLink } from './QuestionSourceLink'
import { StudentQuestionsSection } from './StudentQuestionsSection'

// 029 T061, research R8.

function source(overrides: Partial<QuestionSource>): QuestionSource {
    return {
        kind: 'Recording',
        itemId: 'i1',
        title: 'Week 3',
        timeSeconds: null,
        classroomId: null,
        senderName: null,
        excerpt: null,
        available: true,
        ...overrides,
    }
}

const recording = source({ timeSeconds: 760 })
const slides = source({ kind: 'Document', title: 'Slides' })
const faq = source({ kind: 'Faq', title: 'Where?' })
const chat = source({ kind: 'ChatMessage', classroomId: 'r1', senderName: 'Ana', excerpt: 'Use <b>backoff</b>' })

describe('QuestionSourceLink', () => {
    beforeEach(async () => {
        vi.restoreAllMocks()
        await i18n.changeLanguage('en')
        stubApis()
    })

    it.each([
        ['Recording: Week 3, 12:40', '/recordings/i1?t=760', recording],
        ['Recording: Week 3', '/recordings/i1', source({})],
        ['Recording: Week 3, 0:00', '/recordings/i1?t=0', source({ timeSeconds: 0 })],
        ['FAQ: Where?', '/courses/c1?tab=faq&item=i1', faq],
        ['Chat in Week 3, Ana: Use <b>backoff</b>', '/classrooms/r1/chat?message=i1', chat],
    ])('links "%s" to %s', (name, href, value) => {
        renderAt(<QuestionSourceLink courseId="c1" source={value} />)

        expect(screen.getByRole('link', { name })).toHaveAttribute('href', href)
    })

    it('downloads a document, and says when that fails', async () => {
        const getLink = vi.spyOn(materialsApi, 'getDownloadLink').mockRejectedValue(new Error('offline'))
        const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => {})
        renderAt(<QuestionSourceLink courseId="c1" source={slides} />)

        const button = screen.getByRole('button', { name: 'Document: Slides' })
        fireEvent.click(button)
        expect(await screen.findByRole('alert')).toBeInTheDocument()
        expect(click).not.toHaveBeenCalled()

        getLink.mockResolvedValue({ url: 'http://files.test/slides', expiresAt: '' })
        fireEvent.click(button)
        await waitFor(() => expect(click).toHaveBeenCalledTimes(1))
        expect(getLink).toHaveBeenLastCalledWith('c1', 'i1')
        expect(screen.queryByRole('alert')).toBeNull()
    })

    it.each([
        ['recording', recording],
        ['document', slides],
        ['FAQ entry', faq],
    ])('is plain text once the %s is gone', (_, value) => {
        renderAt(<QuestionSourceLink courseId="c1" source={{ ...value, available: false }} />)

        expect(screen.getByText(/No longer available/)).toHaveTextContent(value.title)
        expect(screen.queryByRole('link')).toBeNull()
        expect(screen.queryByRole('button')).toBeNull()
    })

    it('is in the list as text, inside the link to the conversation', async () => {
        vi.mocked(questionsApi.getQuestions).mockResolvedValue(questionsPage([question({ source: recording })]))
        renderAt(<StudentQuestionsSection course={course()} />, '/courses/c1?tab=questions')

        expect(await screen.findByRole('link', { name: /Why retry\?.*Week 3, 12:40/ }))
            .toHaveAttribute('href', '/courses/c1?tab=questions&question=q1')
    })
})
