import { useState } from 'react'
import { useTranslation } from 'react-i18next'

import type { QuestionCourse, QuestionStatus } from '../types'
import { QuestionsPanel } from './QuestionsPanel'

const FILTERS: readonly (QuestionStatus | null)[] = [null, 'Waiting', 'Answered', 'Resolved']

/** Every question of the course, for its teacher, with a filter by state (029 US1, US4). */
export function QuestionsTab({ course }: { course: QuestionCourse }) {
    const { t } = useTranslation()
    const [status, setStatus] = useState<QuestionStatus | null>(null)

    return (
        <QuestionsPanel course={course} role="teacher" status={status}>
            <div role="group" aria-label={t('questions.filter.label')} className="flex flex-wrap gap-2">
                {FILTERS.map(filter => (
                    <button
                        key={filter}
                        type="button"
                        aria-pressed={filter === status}
                        onClick={() => setStatus(filter)}
                        className={`rounded-full border px-3 py-1 text-sm font-medium ${filter === status
                            ? 'border-blue-600 bg-blue-50 text-blue-700'
                            : 'border-slate-300 bg-white text-slate-700 hover:bg-slate-50'}`}
                    >
                        {t(`questions.filter.${filter?.toLowerCase() ?? 'all'}`)}
                    </button>
                ))}
            </div>
        </QuestionsPanel>
    )
}
