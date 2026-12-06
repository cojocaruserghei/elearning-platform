import { useState } from 'react'
import { useTranslation } from 'react-i18next'

import { ConfirmDialog } from '../../../components/ui/ConfirmDialog'
import { useToast } from '../../../components/ui/Toast'
import { ApiError } from '../../../lib/api-client'
import { useCourseViewer } from '../../courses/hooks/use-course-viewer'
import { useCourseRecordings, useDeleteRecording } from '../hooks/use-recordings'
import { canDeleteRecording } from '../replay'
import type { RecordingListItem } from '../types'
import { RecordingRow } from './RecordingRow'

function deleteErrorKey(error: unknown): string {
    if (error instanceof ApiError) {
        if (error.status === 404) {
            return 'recordings.delete.errors.notFound'
        }

        if (error.status === 409) {
            return 'recordings.delete.errors.conflict'
        }
    }

    return 'recordings.delete.errors.generic'
}

/**
 * The course's recordings (spec 013 US2): a section on the student view (`id="recordings"`) and the
 * Recordings tab on the management view. Admins also get Delete on Ready and Failed rows (US3).
 */
export function RecordingsSection({ courseId, asTab = false }: { courseId: string; asTab?: boolean }) {
    const { t } = useTranslation()
    const { showToast } = useToast()
    const { viewer } = useCourseViewer()
    const { data, isLoading, isError, refetch } = useCourseRecordings(courseId)
    const remove = useDeleteRecording(courseId)
    const [pendingDelete, setPendingDelete] = useState<RecordingListItem | null>(null)
    const isAdmin = viewer?.isAdmin ?? false

    const closeDelete = () => {
        remove.reset()
        setPendingDelete(null)
    }

    return (
        <section
            id={asTab ? undefined : 'recordings'}
            aria-labelledby="recordings-heading"
            className="scroll-mt-20 space-y-3"
        >
            <h3 id="recordings-heading" className={asTab ? 'sr-only' : 'text-lg font-semibold text-slate-900'}>
                {t('recordings.heading')}
            </h3>

            {isLoading && (
                <div className="space-y-2" aria-busy="true" aria-label={t('common.loading')}>
                    {[0, 1].map(index => <div key={index} className="h-14 animate-pulse rounded-lg bg-slate-100" />)}
                </div>
            )}

            {(isError || (!isLoading && !data)) && (
                <div className="rounded-lg border border-red-200 bg-red-50 p-4 text-sm text-red-700">
                    {t('recordings.loadError')}
                    <button type="button" onClick={() => refetch()} className="ml-3 font-medium underline">
                        {t('common.retry')}
                    </button>
                </div>
            )}

            {data && (data.recordings.length === 0
                ? <p className="text-sm text-slate-500">{t('recordings.empty')}</p>
                : (
                    <ul className="divide-y divide-slate-100 rounded-xl border border-slate-200 bg-white">
                        {data.recordings.map(recording => (
                            <RecordingRow
                                key={recording.id}
                                recording={recording}
                                actions={canDeleteRecording(recording, isAdmin) && (
                                    <button
                                        type="button"
                                        onClick={() => {
                                            remove.reset()
                                            setPendingDelete(recording)
                                        }}
                                        className="rounded-lg px-3 py-1.5 text-sm font-medium text-red-700 hover:bg-red-50"
                                        aria-label={`${t('recordings.delete.action')}: ${recording.sessionTitle}`}
                                    >
                                        {t('recordings.delete.action')}
                                    </button>
                                )}
                            />
                        ))}
                    </ul>
                ))}

            {pendingDelete && (
                <ConfirmDialog
                    open
                    destructive
                    title={t('recordings.delete.title')}
                    message={t('recordings.delete.message', { session: pendingDelete.sessionTitle })}
                    confirmLabel={t('recordings.delete.action')}
                    pending={remove.isPending}
                    error={remove.isError ? t(deleteErrorKey(remove.error)) : null}
                    onCancel={closeDelete}
                    onConfirm={() => remove.mutate(pendingDelete.id, {
                        onSuccess: () => {
                            showToast(t('recordings.delete.done', { session: pendingDelete.sessionTitle }))
                            closeDelete()
                        },
                    })}
                />
            )}
        </section>
    )
}
