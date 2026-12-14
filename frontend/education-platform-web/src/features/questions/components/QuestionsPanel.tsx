import { useEffect, useRef, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useSearchParams } from 'react-router-dom'

import { useQuestionConversation } from '../hooks/use-questions'
import { isQuestionGone } from '../question-errors'
import type { QuestionCourse, QuestionRole, QuestionStatus } from '../types'
import { QuestionConversation } from './QuestionConversation'
import { QuestionList } from './QuestionList'

interface QuestionsPanelProps {
    course: QuestionCourse
    role: QuestionRole
    /** Shows only these questions. */
    status?: QuestionStatus | null
    /** Above the list. */
    children?: ReactNode
}

/** The list, or the conversation that `?question=` names (contracts/questions-ui.md "Where the tab is"). */
export function QuestionsPanel({ course, role, status = null, children }: QuestionsPanelProps) {
    const { t } = useTranslation()
    const [searchParams] = useSearchParams()
    const questionId = searchParams.get('question')
    const conversation = useQuestionConversation(course.id, questionId)
    const gone = questionId !== null && isQuestionGone(conversation.error)

    // The link that opened or closed a conversation is no longer in the page, so the focus goes to the top.
    const heading = useRef<HTMLHeadingElement>(null)
    const shown = useRef(questionId)
    useEffect(() => {
        if (shown.current !== questionId) {
            shown.current = questionId
            heading.current?.focus()
        }
    }, [questionId])

    const toList = new URLSearchParams(searchParams)
    toList.delete('question')

    return (
        <section aria-labelledby="questions-heading" className="space-y-4">
            <h3 id="questions-heading" ref={heading} tabIndex={-1} className="sr-only">
                {t(questionId && !gone ? 'questions.conversation.heading' : 'questions.heading')}
            </h3>

            {questionId && !gone
                ? (
                    <>
                        <Link to={{ search: `?${toList}` }} className="inline-block text-sm text-slate-500 hover:text-slate-700">
                            ← {t('questions.back')}
                        </Link>
                        <QuestionConversation key={questionId} course={course} role={role} conversation={conversation} />
                    </>
                )
                : (
                    <>
                        {gone && (
                            <p role="alert" className="rounded-lg border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-800">
                                {t('questions.errors.gone')}
                            </p>
                        )}
                        {children}
                        <QuestionList key={status} courseId={course.id} role={role} status={status} />
                    </>
                )}
        </section>
    )
}
