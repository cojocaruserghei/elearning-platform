import { useId, useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'

import { CharacterCounter } from '../../../components/ui/CharacterCounter'
import { MarkdownEditor } from '../../../components/ui/MarkdownEditor'
import { FAQ_LIMITS, type FaqItemInput } from '../types'

interface FaqItemFormProps {
    title: string
    initial?: FaqItemInput
    pending: boolean
    /** A translated server error. */
    error?: string | null
    onSubmit: (input: FaqItemInput) => void
    onCancel: () => void
}

/** Add or edit an entry; the checks mirror the server's (data-model.md CourseFaqItem). */
export function FaqItemForm({ title, initial, pending, error, onSubmit, onCancel }: FaqItemFormProps) {
    const { t } = useTranslation()
    const id = useId()
    const [question, setQuestion] = useState(initial?.question ?? '')
    const [answer, setAnswer] = useState(initial?.answer ?? '')
    const [submitted, setSubmitted] = useState(false)

    const check = (value: string, limit: number, requiredKey: string) => {
        const trimmed = value.trim()
        if (!trimmed) {
            return t(requiredKey)
        }

        return trimmed.length > limit ? t('faq.validation.tooLong', { limit }) : null
    }

    const questionError = check(question, FAQ_LIMITS.question, 'faq.validation.questionRequired')
    const answerError = check(answer, FAQ_LIMITS.answer, 'faq.validation.answerRequired')

    const submit = (event: FormEvent) => {
        event.preventDefault()
        setSubmitted(true)

        if (!questionError && !answerError) {
            onSubmit({ question: question.trim(), answer: answer.trim() })
        }
    }

    const shownQuestionError = submitted ? questionError : null

    return (
        <form noValidate onSubmit={submit} aria-label={title} className="space-y-4 rounded-xl border border-slate-200 bg-slate-50 p-4">
            <h4 className="font-medium text-slate-900">{title}</h4>

            <div className="space-y-2">
                <label htmlFor={`${id}-question`} className="text-sm font-medium text-slate-700">
                    {t('faq.question')}
                </label>
                <input
                    id={`${id}-question`}
                    value={question}
                    onChange={event => setQuestion(event.target.value)}
                    aria-invalid={Boolean(shownQuestionError)}
                    aria-describedby={`${id}-question-counter${shownQuestionError ? ` ${id}-question-error` : ''}`}
                    className="block w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900 focus:border-blue-500 focus:ring-2 focus:ring-blue-200 focus:outline-none aria-invalid:border-red-400"
                />
                <div className="flex justify-end">
                    <CharacterCounter id={`${id}-question-counter`} length={question.trim().length} limit={FAQ_LIMITS.question} />
                </div>
                {shownQuestionError && <p id={`${id}-question-error`} className="text-sm text-red-600">{shownQuestionError}</p>}
            </div>

            <MarkdownEditor
                label={t('faq.answer')}
                value={answer}
                onChange={setAnswer}
                limit={FAQ_LIMITS.answer}
                error={submitted ? answerError : null}
                rows={6}
            />

            {error && (
                <p role="alert" className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
                    {error}
                </p>
            )}

            <div className="flex flex-col-reverse gap-2 sm:flex-row sm:justify-end">
                <button
                    type="button"
                    onClick={onCancel}
                    disabled={pending}
                    className="rounded-lg border border-slate-300 bg-white px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:opacity-50"
                >
                    {t('common.cancel')}
                </button>
                <button
                    type="submit"
                    disabled={pending}
                    className="rounded-lg bg-blue-600 px-4 py-2 text-sm font-medium text-white hover:bg-blue-700 disabled:cursor-not-allowed disabled:opacity-50"
                >
                    {pending ? t('common.saving') : t('common.save')}
                </button>
            </div>
        </form>
    )
}
