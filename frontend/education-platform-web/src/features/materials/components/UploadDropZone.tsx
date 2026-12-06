import { Upload } from 'lucide-react'
import { useRef, useState, type DragEvent, type KeyboardEvent } from 'react'
import { useTranslation } from 'react-i18next'

import { formatBytes } from '../../../lib/format-bytes'
import { ACCEPT } from '../file-rules'

interface UploadDropZoneProps {
    onFiles: (files: File[]) => void
    /** Space left in the course, when known. */
    remainingBytes: number | null
    disabled?: boolean
}

/**
 * Drop files here or press to choose (contract, Materials staff item 2). A button for keyboard and
 * screen reader users, whose name includes the limits.
 */
export function UploadDropZone({ onFiles, remainingBytes, disabled = false }: UploadDropZoneProps) {
    const { t, i18n } = useTranslation()
    const input = useRef<HTMLInputElement>(null)
    const [over, setOver] = useState(false)

    const hint = remainingBytes === null
        ? t('materials.dropZone.hint')
        : `${t('materials.dropZone.hint')} ${t('materials.dropZone.remaining', { remaining: formatBytes(remainingBytes, i18n.language) })}`

    const open = () => {
        if (!disabled) {
            input.current?.click()
        }
    }

    const onKeyDown = (event: KeyboardEvent<HTMLDivElement>) => {
        if (event.key === 'Enter' || event.key === ' ') {
            event.preventDefault()
            open()
        }
    }

    const onDrop = (event: DragEvent<HTMLDivElement>) => {
        event.preventDefault()
        setOver(false)

        if (!disabled && event.dataTransfer.files.length > 0) {
            onFiles(Array.from(event.dataTransfer.files))
        }
    }

    return (
        <div
            role="button"
            tabIndex={disabled ? -1 : 0}
            aria-disabled={disabled}
            aria-label={disabled ? t('materials.dropZone.archived') : `${t('materials.dropZone.label')}. ${hint}`}
            onClick={open}
            onKeyDown={onKeyDown}
            onDragOver={event => {
                event.preventDefault()
                setOver(!disabled)
            }}
            onDragLeave={() => setOver(false)}
            onDrop={onDrop}
            className={`flex flex-col items-center gap-2 rounded-xl border-2 border-dashed p-6 text-center transition-colors ${disabled
                ? 'cursor-not-allowed border-slate-200 bg-slate-50 text-slate-400'
                : over
                    ? 'cursor-pointer border-blue-500 bg-blue-50 text-blue-700'
                    : 'cursor-pointer border-slate-300 text-slate-600 hover:border-blue-400 focus-visible:border-blue-500 focus-visible:outline-none'}`}
        >
            <Upload aria-hidden="true" className="size-6" />
            <span className="text-sm font-medium">{disabled ? t('materials.dropZone.archived') : t('materials.dropZone.label')}</span>
            {!disabled && <span className="text-xs text-slate-500">{hint}</span>}
            <input
                ref={input}
                type="file"
                multiple
                accept={ACCEPT}
                hidden
                tabIndex={-1}
                data-testid="materials-file-input"
                onChange={event => {
                    if (event.target.files && event.target.files.length > 0) {
                        onFiles(Array.from(event.target.files))
                    }

                    event.target.value = ''
                }}
            />
        </div>
    )
}
