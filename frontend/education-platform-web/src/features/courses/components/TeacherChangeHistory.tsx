import { useTranslation } from 'react-i18next'

import { formatSessionTime } from '../../../lib/date-time'
import { useCourseTeacherChanges } from '../hooks/use-course-teacher'
import type { HistoryUser } from '../types'

interface TeacherChangeHistoryProps {
    courseId: string
}

/** The course's teacher changes, newest first (027 FR-015). Shown to Admins only. */
export function TeacherChangeHistory({ courseId }: TeacherChangeHistoryProps) {
    const { t, i18n } = useTranslation()
    const { data, isLoading, isError } = useCourseTeacherChanges(courseId, true)
    const name = (user: HistoryUser) => user.displayName ?? t('courses.teacher.unknownUser')
    const items = data?.items ?? []

    return (
        <section aria-labelledby="teacher-history-heading" className="space-y-2">
            <h4 id="teacher-history-heading" className="text-sm font-medium text-slate-700">
                {t('courses.teacher.historyTitle')}
            </h4>

            {isLoading && <p className="text-sm text-slate-500">{t('common.loading')}</p>}
            {isError && <p className="text-sm text-red-600">{t('courses.teacher.historyLoadError')}</p>}
            {!isLoading && !isError && items.length === 0 && (
                <p className="text-sm text-slate-500">{t('courses.teacher.historyEmpty')}</p>
            )}

            {items.length > 0 && (
                <ul className="divide-y divide-slate-100 rounded-lg border border-slate-200 text-sm">
                    {items.map(change => (
                        <li key={change.id} className="px-3 py-2 text-slate-700">
                            <span className="block">
                                {t('courses.teacher.historyItem', {
                                    from: name(change.previousTeacher),
                                    to: name(change.newTeacher),
                                })}
                            </span>
                            <span className="block text-xs text-slate-500">
                                {t('courses.teacher.historyBy', {
                                    name: name(change.changedBy),
                                    time: formatSessionTime(change.changedAt, i18n.language),
                                })}
                            </span>
                        </li>
                    ))}
                </ul>
            )}
        </section>
    )
}
