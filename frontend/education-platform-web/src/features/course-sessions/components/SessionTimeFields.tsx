import { useId } from 'react'
import { useTranslation } from 'react-i18next'

interface SessionTimeFieldsProps {
    startsAtLocal: string
    endsAtLocal: string
    onChange: (startsAtLocal: string, endsAtLocal: string) => void
    startError?: string | null
    endError?: string | null
}

const DEFAULT_DURATION_MINUTES = 60

/** Adds minutes to a `datetime-local` value, keeping the same format. */
function addMinutes(localValue: string, minutes: number): string {
    const date = new Date(localValue)

    if (Number.isNaN(date.getTime())) {
        return ''
    }

    date.setMinutes(date.getMinutes() + minutes)
    const pad = (value: number) => String(value).padStart(2, '0')

    return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}` +
        `T${pad(date.getHours())}:${pad(date.getMinutes())}`
}

/**
 * Local start and end inputs (007 FR-008, research R7). The browser's time zone is shown, and the end
 * defaults to one hour after the start.
 */
export function SessionTimeFields({ startsAtLocal, endsAtLocal, onChange, startError, endError }: SessionTimeFieldsProps) {
    const { t } = useTranslation()
    const id = useId()
    const timeZone = Intl.DateTimeFormat().resolvedOptions().timeZone

    const inputClass = 'block w-full rounded-lg border border-slate-300 px-3 py-2 text-sm text-slate-900 focus:border-blue-500 focus:ring-2 focus:ring-blue-200 focus:outline-none aria-invalid:border-red-400'

    return (
        <div className="space-y-2">
            <div className="grid gap-4 sm:grid-cols-2">
                <div className="space-y-1">
                    <label htmlFor={`${id}-start`} className="text-sm font-medium text-slate-700">
                        {t('sessions.form.startsAt')}
                    </label>
                    <input
                        id={`${id}-start`}
                        type="datetime-local"
                        value={startsAtLocal}
                        aria-invalid={Boolean(startError)}
                        aria-describedby={startError ? `${id}-start-error` : `${id}-zone`}
                        onChange={event => {
                            const start = event.target.value
                            onChange(start, endsAtLocal || !start ? endsAtLocal : addMinutes(start, DEFAULT_DURATION_MINUTES))
                        }}
                        className={inputClass}
                    />
                    {startError && <p id={`${id}-start-error`} className="text-sm text-red-600">{startError}</p>}
                </div>

                <div className="space-y-1">
                    <label htmlFor={`${id}-end`} className="text-sm font-medium text-slate-700">
                        {t('sessions.form.endsAt')}
                    </label>
                    <input
                        id={`${id}-end`}
                        type="datetime-local"
                        value={endsAtLocal}
                        aria-invalid={Boolean(endError)}
                        aria-describedby={endError ? `${id}-end-error` : `${id}-zone`}
                        onChange={event => onChange(startsAtLocal, event.target.value)}
                        className={inputClass}
                    />
                    {endError && <p id={`${id}-end-error`} className="text-sm text-red-600">{endError}</p>}
                </div>
            </div>

            <p id={`${id}-zone`} className="text-xs text-slate-500">
                {t('sessions.form.timeZone', { zone: timeZone })}
            </p>
        </div>
    )
}
