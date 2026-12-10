import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { TriangleAlert } from 'lucide-react'

import { ConfirmDialog } from '../../../components/ui/ConfirmDialog'
import { useToast } from '../../../components/ui/Toast'
import { formatSessionTime, formatTimeOfDay } from '../../../lib/date-time'
import { getProblemMessageKey } from '../../../lib/problem-messages'
import type { TeacherOption } from '../../users/types'
import { useReassignCourseTeacher } from '../hooks/use-course-mutations'
import { useCourseTeacherClashes } from '../hooks/use-course-teacher'
import type { Course } from '../types'

import { TeacherPicker } from './TeacherPicker'

interface ChangeTeacherDialogProps {
    open: boolean
    course: Course
    onClose: () => void
}

/**
 * The Admin's "Change teacher" dialog (027 US1): pick another active teacher, see any schedule clashes
 * (FR-016, a warning that never blocks), then confirm. Refusals stay in the dialog (FR-005).
 */
export function ChangeTeacherDialog({ open, course, onClose }: ChangeTeacherDialogProps) {
    const { t, i18n } = useTranslation()
    const { showToast } = useToast()
    const [teacher, setTeacher] = useState<TeacherOption | null>(null)
    const reassign = useReassignCourseTeacher(course.id)
    const clashes = useCourseTeacherClashes(course.id, open ? teacher?.id ?? null : null)

    const close = () => {
        setTeacher(null)
        reassign.reset()
        onClose()
    }

    const choose = (next: TeacherOption | null) => {
        reassign.reset()
        setTeacher(next)
    }

    const clashItems = clashes.data?.items ?? []

    return (
        <ConfirmDialog
            open={open}
            title={t('courses.teacher.dialogTitle', { title: course.title })}
            confirmLabel={t('courses.teacher.confirm')}
            pending={reassign.isPending}
            confirmDisabled={!teacher || clashes.isLoading}
            error={reassign.isError ? t(getProblemMessageKey('reassignTeacher', reassign.error)) : null}
            onCancel={close}
            onConfirm={() => {
                if (!teacher) {
                    return
                }

                reassign.mutate(teacher.id, {
                    onSuccess: () => {
                        showToast(t('courses.teacher.changed', { name: teacher.displayName }))
                        close()
                    },
                })
            }}
        >
            <div className="space-y-4">
                <TeacherPicker
                    value={teacher}
                    onChange={choose}
                    disabled={reassign.isPending}
                    excludeId={course.teacherId}
                />

                {teacher && clashes.isLoading && (
                    <p className="text-sm text-slate-500">{t('courses.teacher.checkingClashes')}</p>
                )}

                {teacher && clashes.isError && (
                    <p role="status" className="text-sm text-amber-700">{t('courses.teacher.clashesUnavailable')}</p>
                )}

                {teacher && clashItems.length > 0 && (
                    <div role="alert" className="space-y-2 rounded-lg border border-amber-200 bg-amber-50 p-3 text-sm text-amber-900">
                        <p className="flex items-center gap-2 font-medium">
                            <TriangleAlert aria-hidden="true" className="size-4" />
                            {t('courses.teacher.clashWarning', { count: clashItems.length, name: teacher.displayName })}
                        </p>
                        <ul className="list-disc space-y-1 pl-5">
                            {clashItems.map(clash => (
                                <li key={`${clash.session.id}-${clash.clashingSession.id}`}>
                                    {t('courses.teacher.clashItem', {
                                        session: clash.session.title,
                                        time: formatSessionTime(clash.session.startsAt, i18n.language),
                                        other: clash.clashingSession.title,
                                        course: clash.clashingSession.courseTitle,
                                        otherTime: `${formatSessionTime(clash.clashingSession.startsAt, i18n.language)} – ${formatTimeOfDay(clash.clashingSession.endsAt, i18n.language)}`,
                                    })}
                                </li>
                            ))}
                        </ul>
                        <p>{t('courses.teacher.clashStillAllowed')}</p>
                    </div>
                )}
            </div>
        </ConfirmDialog>
    )
}
