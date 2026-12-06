import { useEffect, useId, useRef, useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'

import { formatBytes } from '../../../lib/format-bytes'
import { useMaterials } from '../../materials/hooks/use-materials'
import type { ClassroomHub } from '../hub/classroom-hub'
import { useShareDocument, type ShareFailure } from '../hooks/use-share-document'
import { checkShareFile, SHARE_ACCEPT, type ShareFileProblem } from '../share-validation'
import { CHAT_MAX_LENGTH } from './ChatPanel'

type Tab = 'upload' | 'materials'

interface ShareDocumentDialogProps {
    open: boolean
    courseId: string
    getHub: () => ClassroomHub | null
    onClose: () => void
}

const FILE_PROBLEM_KEYS: Record<ShareFileProblem, string> = {
    type: 'materials.errors.type',
    tooLarge: 'materials.errors.tooLarge',
    empty: 'materials.errors.content',
}

/** The teacher's Share document dialog (017 contracts/classroom-ui.md): Upload file | Course materials. */
export function ShareDocumentDialog({ open, courseId, getHub, onClose }: ShareDocumentDialogProps) {
    const { t, i18n } = useTranslation()
    const dialogRef = useRef<HTMLDialogElement>(null)
    const titleId = useId()
    const [tab, setTab] = useState<Tab>('upload')
    const [file, setFile] = useState<File | null>(null)
    const [materialId, setMaterialId] = useState<string | null>(null)
    const [search, setSearch] = useState('')
    const [content, setContent] = useState('')
    const [error, setError] = useState<string | null>(null)
    const { share, progress, isSharing } = useShareDocument(courseId, getHub)
    const materials = useMaterials(courseId)
    const clean = (materials.data?.materials ?? [])
        .filter(material => material.scanStatus === 'Clean')
        .filter(material => {
            const query = search.trim().toLowerCase()
            return query === '' || (material.title ?? material.fileName).toLowerCase().includes(query) || material.fileName.toLowerCase().includes(query)
        })

    useEffect(() => {
        const dialog = dialogRef.current

        if (!dialog) return

        if (open && !dialog.open) {
            if (typeof dialog.showModal === 'function') dialog.showModal()
            else dialog.setAttribute('open', '')
        } else if (!open && dialog.open) {
            if (typeof dialog.close === 'function') dialog.close()
            else dialog.removeAttribute('open')
        }
    }, [open])

    const reset = () => {
        setFile(null)
        setMaterialId(null)
        setSearch('')
        setContent('')
        setError(null)
        setTab('upload')
    }

    const close = () => {
        if (isSharing) return

        reset()
        onClose()
    }

    const messageOf = (failure: ShareFailure): string => failure.kind === 'upload'
        ? t(`materials.errors.${failure.error.key}`, { remaining: formatBytes(failure.error.remainingBytes ?? 0, i18n.language) })
        : failure.message ?? t('classroom.share.failed')

    const fileProblem = file ? checkShareFile(file) : null
    const canSubmit = !isSharing && content.length <= CHAT_MAX_LENGTH
        && (tab === 'upload' ? file !== null && fileProblem === null : materialId !== null)

    const submit = async (event: FormEvent) => {
        event.preventDefault()

        if (!canSubmit) return

        setError(null)
        const text = content.trim() === '' ? null : content.trim()
        const failure = await share(tab === 'upload' ? { file: file! } : { materialId: materialId! }, text)

        if (failure) {
            setError(messageOf(failure))
            return
        }

        reset()
        onClose()
    }

    const tabClass = (value: Tab) => `rounded-md px-3 py-1.5 text-sm font-medium ${tab === value ? 'bg-white text-slate-900 shadow-sm' : 'text-slate-600 hover:text-slate-900'}`

    return (
        <dialog
            ref={dialogRef}
            aria-labelledby={titleId}
            onCancel={event => {
                event.preventDefault()
                close()
            }}
            className="m-auto w-[calc(100%-2rem)] max-w-lg rounded-xl p-0 shadow-xl backdrop:bg-slate-900/40"
        >
            <form onSubmit={event => void submit(event)} className="space-y-4 p-6">
                <h2 id={titleId} className="text-lg font-semibold text-slate-900">{t('classroom.share.title')}</h2>

                <div role="tablist" aria-label={t('classroom.share.title')} className="inline-flex rounded-lg bg-slate-100 p-1">
                    <button type="button" role="tab" aria-selected={tab === 'upload'} className={tabClass('upload')} onClick={() => setTab('upload')}>
                        {t('classroom.share.uploadTab')}
                    </button>
                    <button type="button" role="tab" aria-selected={tab === 'materials'} className={tabClass('materials')} onClick={() => setTab('materials')}>
                        {t('classroom.share.materialsTab')}
                    </button>
                </div>

                {tab === 'upload' ? (
                    <div role="tabpanel" className="space-y-2">
                        <label className="block space-y-1 text-sm font-medium text-slate-700">
                            <span>{t('classroom.share.chooseFile')}</span>
                            <input
                                type="file"
                                accept={SHARE_ACCEPT}
                                disabled={isSharing}
                                onChange={event => setFile(event.target.files?.[0] ?? null)}
                                className="block w-full text-sm"
                            />
                        </label>
                        <p className="text-xs text-slate-500">{t('classroom.share.fileRules')}</p>
                        {fileProblem && <p role="alert" className="text-sm text-red-700">{t(FILE_PROBLEM_KEYS[fileProblem])}</p>}
                        {progress !== null && (
                            <progress
                                value={Math.round(progress * 100)}
                                max={100}
                                aria-label={t('classroom.share.uploading')}
                                className="h-2 w-full"
                            />
                        )}
                    </div>
                ) : (
                    <div role="tabpanel" className="space-y-2">
                        <label className="block space-y-1 text-sm font-medium text-slate-700">
                            <span>{t('classroom.share.search')}</span>
                            <input
                                type="search"
                                value={search}
                                onChange={event => setSearch(event.target.value)}
                                className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
                            />
                        </label>
                        <fieldset className="max-h-56 space-y-1 overflow-y-auto">
                            <legend className="sr-only">{t('classroom.share.materialsTab')}</legend>
                            {materials.isLoading && <p className="text-sm text-slate-500">{t('common.loading')}</p>}
                            {!materials.isLoading && clean.length === 0 && <p className="text-sm text-slate-500">{t('classroom.share.noMaterials')}</p>}
                            {clean.map(material => (
                                <label key={material.id} className="flex cursor-pointer items-center gap-2 rounded-lg px-2 py-1.5 text-sm hover:bg-slate-50">
                                    <input
                                        type="radio"
                                        name="shared-material"
                                        checked={materialId === material.id}
                                        onChange={() => setMaterialId(material.id)}
                                    />
                                    <span className="min-w-0 flex-1 truncate">{material.title ?? material.fileName}</span>
                                    <span className="text-xs text-slate-500">{formatBytes(material.sizeBytes, i18n.language)}</span>
                                </label>
                            ))}
                        </fieldset>
                    </div>
                )}

                <label className="block space-y-1 text-sm font-medium text-slate-700">
                    <span>{t('classroom.share.message')}</span>
                    <textarea
                        rows={2}
                        value={content}
                        onChange={event => setContent(event.target.value)}
                        className="w-full resize-none rounded-lg border border-slate-300 px-3 py-2 text-sm"
                    />
                </label>

                {error && <p role="alert" className="rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700">{error}</p>}

                <div className="flex flex-col-reverse gap-2 sm:flex-row sm:justify-end">
                    <button
                        type="button"
                        onClick={close}
                        disabled={isSharing}
                        className="rounded-lg border border-slate-300 bg-white px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
                    >
                        {t('common.cancel')}
                    </button>
                    <button
                        type="submit"
                        disabled={!canSubmit}
                        className="rounded-lg bg-blue-600 px-4 py-2 text-sm font-medium text-white hover:bg-blue-700 disabled:opacity-50"
                    >
                        {isSharing ? t('classroom.share.sharing') : t('classroom.share.submit')}
                    </button>
                </div>
            </form>
        </dialog>
    )
}
