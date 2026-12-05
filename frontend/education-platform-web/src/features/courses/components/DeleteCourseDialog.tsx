import { useTranslation } from 'react-i18next'

import { ConfirmDialog } from '../../../components/ui/ConfirmDialog'
import { useToast } from '../../../components/ui/Toast'
import { getProblemMessageKey } from '../../../lib/problem-messages'
import { useDeleteCourse } from '../hooks/use-course-mutations'

interface DeleteCourseDialogProps {
    open: boolean
    courseId: string
    courseTitle: string
    onClose: () => void
    onDeleted?: () => void
}

/** Confirms deleting a Draft and shows the 409 when it has content (007 US3, FR-007). */
export function DeleteCourseDialog({ open, courseId, courseTitle, onClose, onDeleted }: DeleteCourseDialogProps) {
    const { t } = useTranslation()
    const { showToast } = useToast()
    const deleteCourse = useDeleteCourse()

    const close = () => {
        deleteCourse.reset()
        onClose()
    }

    return (
        <ConfirmDialog
            open={open}
            destructive
            title={t('courses.delete.confirmTitle')}
            message={t('courses.delete.confirmMessage', { title: courseTitle })}
            confirmLabel={t('courses.delete.confirm')}
            pending={deleteCourse.isPending}
            error={deleteCourse.isError ? t(getProblemMessageKey('deleteCourse', deleteCourse.error)) : null}
            onCancel={close}
            onConfirm={() => deleteCourse.mutate(courseId, {
                onSuccess: () => {
                    showToast(t('courses.delete.deleted'))
                    close()
                    onDeleted?.()
                },
            })}
        />
    )
}
