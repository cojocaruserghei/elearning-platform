import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useSearchParams } from 'react-router-dom'

import { studentWritingOff } from '../question-actions'
import type { QuestionCourse } from '../types'
import { AskQuestionForm } from './AskQuestionForm'
import { QuestionsPanel } from './QuestionsPanel'

/** The student's own questions, and asking a new one (029 US1). */
export function StudentQuestionsSection({ course }: { course: QuestionCourse }) {
    const { t } = useTranslation()
    const [, setSearchParams] = useSearchParams()
    const [asking, setAsking] = useState(false)
    const writingOff = studentWritingOff(course.status)

    const open = (questionId: string) => {
        setAsking(false)
        setSearchParams(params => {
            const next = new URLSearchParams(params)
            next.set('question', questionId)
            return next
        })
    }

    return (
        <QuestionsPanel course={course} role="student">
            {writingOff && (
                <p className="rounded-lg bg-slate-50 p-4 text-sm text-slate-600">{t(`questions.askingOff.${writingOff}`)}</p>
            )}

            {!writingOff && (asking
                ? (
                    <AskQuestionForm
                        course={course}
                        onAsked={question => open(question.id)}
                        onCancel={() => setAsking(false)}
                    />
                )
                : (
                    <button
                        type="button"
                        onClick={() => setAsking(true)}
                        className="rounded-lg bg-blue-600 px-4 py-2 text-sm font-medium text-white hover:bg-blue-700"
                    >
                        {t('questions.ask.open')}
                    </button>
                ))}
        </QuestionsPanel>
    )
}
