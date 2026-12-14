import { useState } from 'react'
import { useTranslation } from 'react-i18next'

import { useAskQuestion } from '../hooks/use-question-mutations'
import { getQuestionErrorKey } from '../question-errors'
import { findSourceProblem, sourceProblemOf, toSourceInput, type SourceDraft, type SourceProblem } from '../source-draft'
import { QUESTION_LIMITS, type Question, type QuestionCourse } from '../types'
import { QuestionTextForm } from './QuestionTextForm'
import { SourcePicker } from './SourcePicker'

interface AskQuestionFormProps {
    course: QuestionCourse
    onAsked: (question: Question) => void
    onCancel: () => void
}

/**
 * A student asks the course's teacher, may say what it is about, and reads first who will see it (029 US1,
 * US3, FR-003, FR-018).
 */
export function AskQuestionForm({ course, onAsked, onCancel }: AskQuestionFormProps) {
    const { t } = useTranslation()
    const ask = useAskQuestion(course)
    const [source, setSource] = useState<SourceDraft | null>(null)
    const [problem, setProblem] = useState<SourceProblem | null>(null)

    const check = () => {
        const found = findSourceProblem(source)
        setProblem(found)
        return found === null
    }

    const send = async (text: string) => {
        try {
            onAsked(await ask.mutateAsync({ text, source: toSourceInput(source) }))
        } catch (error) {
            setProblem(sourceProblemOf(error))
            throw error
        }
    }

    return (
        <div className="rounded-xl border border-slate-200 bg-slate-50 p-4">
            <QuestionTextForm
                autoFocus
                label={t('questions.ask.label')}
                sendLabel={t('questions.ask.send')}
                limit={QUESTION_LIMITS.studentMessage}
                rows={5}
                note={t('questions.ask.privacy')}
                // A refused source is shown at the source.
                error={ask.error && sourceProblemOf(ask.error) === null ? t(getQuestionErrorKey(ask.error)) : null}
                onCheck={check}
                onSend={send}
                onCancel={onCancel}
            >
                <SourcePicker
                    courseId={course.id}
                    value={source}
                    problem={problem}
                    onChange={next => {
                        setSource(next)
                        setProblem(null)
                    }}
                />
            </QuestionTextForm>
        </div>
    )
}
