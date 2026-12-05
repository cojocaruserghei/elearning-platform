import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router-dom'

import { ConfirmDialog } from '../../../components/ui/ConfirmDialog'
import { useToast } from '../../../components/ui/Toast'
import { getProblemMessageKey, type ProblemAction } from '../../../lib/problem-messages'
import type { CourseAction } from '../course-actions'
import { useChangeCourseStatus, type CourseStatusCommand } from '../hooks/use-course-mutations'
import type { Course } from '../types'
import { DeleteCourseDialog } from './DeleteCourseDialog'

const problemActions: Record<CourseStatusCommand, ProblemAction> = {
    publish: 'publishCourse',
    unpublish: 'unpublishCourse',
    archive: 'archiveCourse',
    restore: 'restoreCourse',
}

const statusCommands: CourseStatusCommand[] = ['publish', 'unpublish', 'archive', 'restore']

interface CourseStatusActionsProps {
    course: Course
    actions: CourseAction[]
}

/**
 * Publish, Unpublish, Archive, Restore and Delete, each behind a confirmation (007 US2, US3, FR-006).
 * The offered set comes from getCourseActions.
 */
export function CourseStatusActions({ course, actions }: CourseStatusActionsProps) {
    const { t } = useTranslation()
    const navigate = useNavigate()
    const { showToast } = useToast()
    const changeStatus = useChangeCourseStatus(course.id)
    const [pendingCommand, setPendingCommand] = useState<CourseStatusCommand | null>(null)
    const [confirmDelete, setConfirmDelete] = useState(false)

    const offered = statusCommands.filter(command => actions.includes(command))

    const close = () => {
        changeStatus.reset()
        setPendingCommand(null)
    }

    if (offered.length === 0 && !actions.includes('delete')) {
        return null
    }

    return (
        <div className="flex flex-wrap gap-2">
            {offered.map(command => (
                <button
                    key={command}
                    type="button"
                    onClick={() => setPendingCommand(command)}
                    className={command === 'publish' || command === 'restore'
                        ? 'rounded-lg bg-blue-600 px-4 py-2 text-sm font-medium text-white hover:bg-blue-700'
                        : 'rounded-lg border border-slate-300 bg-white px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50'}
                >
                    {t(`courses.manage.actions.${command}`)}
                </button>
            ))}

            {actions.includes('delete') && (
                <button
                    type="button"
                    onClick={() => setConfirmDelete(true)}
                    className="rounded-lg border border-red-200 bg-white px-4 py-2 text-sm font-medium text-red-600 hover:bg-red-50"
                >
                    {t('courses.delete.button')}
                </button>
            )}

            {pendingCommand && (
                <ConfirmDialog
                    open
                    destructive={pendingCommand === 'archive'}
                    title={t(`courses.manage.confirm.${pendingCommand}Title`)}
                    message={t(`courses.manage.confirm.${pendingCommand}Message`, { title: course.title })}
                    confirmLabel={t(`courses.manage.actions.${pendingCommand}`)}
                    pending={changeStatus.isPending}
                    error={changeStatus.isError
                        ? t(getProblemMessageKey(problemActions[pendingCommand], changeStatus.error))
                        : null}
                    onCancel={close}
                    onConfirm={() => changeStatus.mutate(pendingCommand, {
                        onSuccess: () => {
                            showToast(t(`courses.manage.done.${pendingCommand}`))
                            close()
                        },
                    })}
                />
            )}

            <DeleteCourseDialog
                open={confirmDelete}
                courseId={course.id}
                courseTitle={course.title}
                onClose={() => setConfirmDelete(false)}
                onDeleted={() => navigate('/courses')}
            />
        </div>
    )
}
