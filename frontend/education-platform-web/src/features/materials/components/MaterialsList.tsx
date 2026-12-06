import { useState } from 'react'
import { useTranslation } from 'react-i18next'

import { ConfirmDialog } from '../../../components/ui/ConfirmDialog'
import { useToast } from '../../../components/ui/Toast'
import { getContentProblemKey } from '../../../lib/problem-messages'
import { useDeleteMaterial, useDownloadMaterial } from '../hooks/use-material-actions'
import type { Material } from '../types'
import { MaterialRow } from './MaterialRow'

interface MaterialsListProps {
    courseId: string
    materials: Material[]
    staff: boolean
    canDelete: boolean
}

/** The list, newest first as the API sends it, with Download and (for staff) Delete. */
export function MaterialsList({ courseId, materials, staff, canDelete }: MaterialsListProps) {
    const { t } = useTranslation()
    const { showToast } = useToast()
    const download = useDownloadMaterial(courseId)
    const remove = useDeleteMaterial(courseId)
    const [pendingDelete, setPendingDelete] = useState<Material | null>(null)

    const closeDelete = () => {
        remove.reset()
        setPendingDelete(null)
    }

    return (
        <>
            <ul className="divide-y divide-slate-100 rounded-xl border border-slate-200 bg-white">
                {materials.map(material => (
                    <MaterialRow
                        key={material.id}
                        material={material}
                        staff={staff}
                        canDelete={canDelete}
                        downloading={download.isPending && download.variables === material.id}
                        downloadFailed={download.isError && download.variables === material.id}
                        onDownload={() => download.mutate(material.id)}
                        onDelete={() => {
                            remove.reset()
                            setPendingDelete(material)
                        }}
                    />
                ))}
            </ul>

            {pendingDelete && (
                <ConfirmDialog
                    open
                    destructive
                    title={t('materials.confirmDelete.title')}
                    message={t('materials.confirmDelete.message', { name: pendingDelete.title ?? pendingDelete.fileName })}
                    confirmLabel={t('materials.delete')}
                    pending={remove.isPending}
                    error={remove.isError ? t(getContentProblemKey(remove.error, 'materials')) : null}
                    onCancel={closeDelete}
                    onConfirm={() => remove.mutate(pendingDelete.id, {
                        onSuccess: () => {
                            showToast(t('materials.deleted', { name: pendingDelete.title ?? pendingDelete.fileName }))
                            closeDelete()
                        },
                    })}
                />
            )}
        </>
    )
}
