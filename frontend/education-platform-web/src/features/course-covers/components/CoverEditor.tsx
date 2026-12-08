import { useEffect, useId, useRef, useState, type ChangeEvent } from 'react'
import Cropper, { type Area } from 'react-easy-crop'
import { useTranslation } from 'react-i18next'

import { ConfirmDialog } from '../../../components/ui/ConfirmDialog'
import { useToast } from '../../../components/ui/Toast'
import { ApiError } from '../../../lib/api-client'
import type { Course } from '../../courses/types'
import { errorCode } from '../../profiles/field-errors'
import {
    COVER_ASPECT,
    COVER_EXTENSIONS,
    checkCoverFile,
    isBigEnough,
    maxCoverZoom,
    normalizeCrop,
    readImageSize,
    type CoverFileProblem,
} from '../cover-rules'
import { useRemoveCourseCover, useUploadCourseCover } from '../hooks/use-course-cover-upload'
import { CourseCover } from './CourseCover'
import { CoverPlaceholder } from './CoverPlaceholder'

type ImageSize = { width: number, height: number }

interface Picked {
    file: File
    src: string
    size: ImageSize
}

interface CoverEditorProps {
    course: Course
    /** Reads the picture's upright size; replaced in tests, where jsdom can't decode pictures. */
    readSize?: (file: File) => Promise<ImageSize>
}

/**
 * The cover section of the course page for the owner and Admins (019 US1, contracts/ui.md "CoverEditor"):
 * choose a picture, frame it at 16:9, save, and see Checking or Rejected until the scan ends.
 */
export function CoverEditor({ course, readSize = readImageSize }: CoverEditorProps) {
    const { t } = useTranslation()
    const { showToast } = useToast()
    const inputId = useId()
    const upload = useUploadCourseCover(course.id)
    const remove = useRemoveCourseCover(course.id)
    const [clientError, setClientError] = useState<string | null>(null)
    const [picked, setPicked] = useState<Picked | null>(null)
    const [confirmingRemove, setConfirmingRemove] = useState(false)
    // Dismiss hides Rejected for this page view only; the server keeps it until the next upload or remove.
    const [rejectedDismissed, setRejectedDismissed] = useState(false)

    const hasCover = Boolean(course.coverUrl)
    const status = course.coverUploadStatus ?? null

    useEffect(() => () => {
        if (picked) {
            URL.revokeObjectURL(picked.src)
        }
    }, [picked])

    async function handleFile(event: ChangeEvent<HTMLInputElement>) {
        const file = event.target.files?.[0]
        event.target.value = ''

        if (!file) {
            return
        }

        let problem: CoverFileProblem | null = checkCoverFile(file)
        let size: ImageSize | null = null

        if (!problem) {
            try {
                size = await readSize(file)
                problem = isBigEnough(size) ? null : 'tooSmall'
            } catch {
                problem = 'wrongType'
            }
        }

        if (problem || !size) {
            setClientError(t(`courseCover.${problem ?? 'wrongType'}`))
            return
        }

        setClientError(null)
        upload.reset()
        setPicked({ file, src: URL.createObjectURL(file), size })
    }

    async function handleSave(file: File, crop: Area, size: ImageSize, onProgress: (percent: number) => void) {
        try {
            await upload.mutateAsync({
                file,
                crop: normalizeCrop(crop, size),
                onProgress: (loaded, total) => onProgress(total > 0 ? Math.round((loaded / total) * 100) : 0),
            })
            setRejectedDismissed(false)
            setPicked(null)
        } catch (error) {
            if (!(error instanceof ApiError && (error.status === 400 || error.status === 413))) {
                showToast(t('courseCover.uploadFailed'))
            }
        }
    }

    async function handleRemove() {
        try {
            await remove.mutateAsync()
            setConfirmingRemove(false)
            setRejectedDismissed(false)
            showToast(t('courseCover.removed'))
        } catch {
            // Shown inside the dialog.
        }
    }

    const uploadProblem = upload.error instanceof ApiError && (upload.error.status === 400 || upload.error.status === 413)
        ? t(`courseCover.errors.${errorCode(upload.error) ?? 'unknown'}`, { defaultValue: t('courseCover.uploadFailed') })
        : null

    return (
        <section aria-labelledby={`${inputId}-heading`} className="space-y-3 rounded-xl border border-slate-200 bg-white p-5">
            <h3 id={`${inputId}-heading`} className="text-base font-semibold text-slate-900">
                {t('courseCover.heading')}
            </h3>

            <div className="flex flex-col gap-4 sm:flex-row sm:items-start">
                <div className="w-full overflow-hidden rounded-lg border border-slate-200 sm:w-64">
                    {hasCover
                        ? <CourseCover url={course.coverUrl} title={course.title} />
                        : <CoverPlaceholder title={course.title} label={t('courseCover.placeholderLabel')} />}
                </div>

                <div className="space-y-2">
                    {status === 'Scanning' && (
                        <p role="status" className="text-sm text-slate-600">{t('courseCover.checking')}</p>
                    )}
                    {status === 'Rejected' && !rejectedDismissed && (
                        <div role="alert" className="flex items-start gap-3 rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700">
                            <span>{t('courseCover.rejected')}</span>
                            <button
                                type="button"
                                onClick={() => setRejectedDismissed(true)}
                                className="ml-auto shrink-0 font-medium underline hover:no-underline"
                            >
                                {t('courseCover.dismiss')}
                            </button>
                        </div>
                    )}

                    <div className="flex flex-wrap gap-2">
                        <label
                            htmlFor={inputId}
                            className="cursor-pointer rounded-lg bg-indigo-600 px-3 py-1.5 text-sm font-medium text-white hover:bg-indigo-700 focus-within:outline focus-within:outline-2 focus-within:outline-offset-2 focus-within:outline-indigo-600"
                        >
                            {hasCover ? t('courseCover.change') : t('courseCover.choose')}
                            <input
                                id={inputId}
                                type="file"
                                accept={COVER_EXTENSIONS.join(',')}
                                onChange={handleFile}
                                disabled={upload.isPending}
                                className="sr-only"
                            />
                        </label>

                        {(hasCover || status !== null) && (
                            <button
                                type="button"
                                onClick={() => setConfirmingRemove(true)}
                                className="rounded-lg border border-slate-300 px-3 py-1.5 text-sm font-medium text-slate-700 hover:bg-slate-50"
                            >
                                {t('courseCover.remove')}
                            </button>
                        )}
                    </div>

                    <p className="text-xs text-slate-500">{t('courseCover.rules')}</p>

                    {clientError && <p role="alert" className="text-sm text-red-700">{clientError}</p>}
                </div>
            </div>

            {picked && (
                <CoverFrameDialog
                    picked={picked}
                    courseTitle={course.title}
                    pending={upload.isPending}
                    error={uploadProblem}
                    onSave={handleSave}
                    onCancel={() => {
                        upload.reset()
                        setPicked(null)
                    }}
                />
            )}

            <ConfirmDialog
                open={confirmingRemove}
                title={t('courseCover.removeConfirmTitle')}
                message={t('courseCover.removeConfirmBody')}
                confirmLabel={t('courseCover.remove')}
                destructive
                pending={remove.isPending}
                error={remove.isError ? t('common.unexpectedError') : null}
                onConfirm={handleRemove}
                onCancel={() => setConfirmingRemove(false)}
            />
        </section>
    )
}

interface CoverFrameDialogProps {
    picked: Picked
    courseTitle: string
    pending: boolean
    error: string | null
    onSave: (file: File, crop: Area, size: ImageSize, onProgress: (percent: number) => void) => void
    onCancel: () => void
}

/** Framing at 16:9 (019 research R2): drag, wheel, pinch, arrow keys and a zoom slider; a card preview. */
function CoverFrameDialog({ picked, courseTitle, pending, error, onSave, onCancel }: CoverFrameDialogProps) {
    const { t } = useTranslation()
    const titleId = useId()
    const zoomId = useId()
    const dialogRef = useRef<HTMLDialogElement>(null)
    const [position, setPosition] = useState({ x: 0, y: 0 })
    const [zoom, setZoom] = useState(1)
    const [areaPixels, setAreaPixels] = useState<Area | null>(null)
    const [areaPercent, setAreaPercent] = useState<Area | null>(null)
    const [progress, setProgress] = useState<number | null>(null)
    const maxZoom = maxCoverZoom(picked.size)

    useEffect(() => {
        const dialog = dialogRef.current

        if (dialog && !dialog.open) {
            // jsdom has no showModal; fall back to the open attribute there.
            if (typeof dialog.showModal === 'function') {
                dialog.showModal()
            } else {
                dialog.setAttribute('open', '')
            }
        }
    }, [])

    return (
        <dialog
            ref={dialogRef}
            aria-labelledby={titleId}
            onCancel={event => {
                event.preventDefault()

                if (!pending) {
                    onCancel()
                }
            }}
            className="m-auto w-[calc(100%-2rem)] max-w-2xl rounded-xl p-0 shadow-xl backdrop:bg-slate-900/40"
        >
            <div className="space-y-4 p-6">
                <h2 id={titleId} className="text-lg font-semibold text-slate-900">{t('courseCover.frameTitle')}</h2>
                <p className="text-sm text-slate-600">{t('courseCover.frameHelp')}</p>

                <div className="relative aspect-video w-full overflow-hidden rounded-lg bg-slate-900">
                    <Cropper
                        image={picked.src}
                        crop={position}
                        zoom={zoom}
                        minZoom={1}
                        maxZoom={maxZoom}
                        aspect={COVER_ASPECT}
                        onCropChange={setPosition}
                        onZoomChange={setZoom}
                        onCropComplete={(percent, pixels) => {
                            setAreaPercent(percent)
                            setAreaPixels(pixels)
                        }}
                    />
                </div>

                <div className="flex flex-col gap-4 sm:flex-row sm:items-end">
                    <div className="flex-1 space-y-1">
                        <label htmlFor={zoomId} className="block text-sm font-medium text-slate-700">
                            {t('courseCover.zoom')}
                        </label>
                        <input
                            id={zoomId}
                            type="range"
                            min={1}
                            max={maxZoom}
                            step={0.01}
                            value={zoom}
                            onChange={event => setZoom(Number(event.target.value))}
                            className="w-full accent-indigo-600"
                        />
                    </div>

                    <div className="w-40 shrink-0 space-y-1">
                        <p className="text-xs font-medium text-slate-500">{t('courseCover.preview')}</p>
                        <CardPreview src={picked.src} area={areaPercent} title={courseTitle} />
                    </div>
                </div>

                {progress !== null && pending && (
                    <p role="status" className="text-sm text-slate-600">
                        {t('courseCover.uploading', { percent: progress })}
                    </p>
                )}

                {error && (
                    <p role="alert" className="rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700">{error}</p>
                )}

                <div className="flex flex-col-reverse gap-2 pt-2 sm:flex-row sm:justify-end">
                    <button
                        type="button"
                        onClick={onCancel}
                        disabled={pending}
                        className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:opacity-50"
                    >
                        {t('courseCover.cancel')}
                    </button>
                    <button
                        type="button"
                        disabled={pending || !areaPixels}
                        onClick={() => {
                            if (areaPixels) {
                                setProgress(0)
                                onSave(picked.file, areaPixels, picked.size, setProgress)
                            }
                        }}
                        className="rounded-lg bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-700 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-indigo-600 disabled:cursor-not-allowed disabled:opacity-50"
                    >
                        {pending ? t('common.saving') : t('courseCover.save')}
                    </button>
                </div>
            </div>
        </dialog>
    )
}

/** A small card-shaped view of the framed area, from the cropper's percentages. */
function CardPreview({ src, area, title }: { src: string, area: Area | null, title: string }) {
    if (!area || area.width <= 0 || area.height <= 0) {
        return (
            <div className="overflow-hidden rounded-md border border-slate-200">
                <CoverPlaceholder title={title} />
            </div>
        )
    }

    const left = area.width >= 100 ? 0 : (area.x / (100 - area.width)) * 100
    const top = area.height >= 100 ? 0 : (area.y / (100 - area.height)) * 100

    return (
        <div
            data-testid="cover-card-preview"
            aria-hidden="true"
            className="aspect-video w-full rounded-md border border-slate-200 bg-no-repeat"
            style={{
                backgroundImage: `url(${src})`,
                backgroundSize: `${(100 / area.width) * 100}% ${(100 / area.height) * 100}%`,
                backgroundPosition: `${left}% ${top}%`,
            }}
        />
    )
}
