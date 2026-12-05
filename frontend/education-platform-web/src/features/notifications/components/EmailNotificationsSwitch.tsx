import { useId, useState } from 'react'
import { useTranslation } from 'react-i18next'

import {
    useNotificationPreferences,
    useUpdateNotificationPreferences,
} from '../hooks/use-notification-preferences'

/**
 * The "Email notifications" switch (011 US4, FR-005). Off stops optional emails only; in-app
 * notifications and required emails such as password resets still arrive.
 */
export function EmailNotificationsSwitch() {
    const { t } = useTranslation()
    const labelId = useId()
    const descriptionId = useId()
    const { data, isLoading, isError, refetch } = useNotificationPreferences()
    const update = useUpdateNotificationPreferences()
    const [saved, setSaved] = useState(false)

    if (isLoading) {
        return <p className="text-sm text-slate-500" role="status">{t('common.loading')}</p>
    }

    if (isError || !data) {
        return (
            <div className="rounded-lg border border-red-200 bg-red-50 p-4">
                <p className="text-sm font-medium text-red-800">{t('common.error')}</p>
                <button
                    type="button"
                    onClick={() => refetch()}
                    className="mt-3 rounded-lg bg-red-700 px-3 py-1.5 text-sm font-medium text-white hover:bg-red-800"
                >
                    {t('common.retry')}
                </button>
            </div>
        )
    }

    const enabled = data.emailNotificationsEnabled

    function toggle() {
        setSaved(false)
        update.mutate(!enabled, { onSuccess: () => setSaved(true) })
    }

    return (
        <div>
            <div className="flex items-start justify-between gap-6">
                <div>
                    <p id={labelId} className="text-sm font-medium text-slate-900">
                        {t('settings.notifications.emailLabel')}
                    </p>
                    <p id={descriptionId} className="mt-1 text-sm text-slate-500">
                        {t('settings.notifications.emailDescription')}
                    </p>
                </div>

                <button
                    type="button"
                    role="switch"
                    aria-checked={enabled}
                    aria-labelledby={labelId}
                    aria-describedby={descriptionId}
                    disabled={update.isPending}
                    onClick={toggle}
                    className={`relative inline-flex h-6 w-11 shrink-0 items-center rounded-full transition focus:outline-none focus-visible:ring-2 focus-visible:ring-indigo-500 focus-visible:ring-offset-2 disabled:cursor-not-allowed disabled:opacity-60 ${enabled ? 'bg-indigo-600' : 'bg-slate-300'}`}
                >
                    <span
                        aria-hidden="true"
                        className={`inline-block h-5 w-5 rounded-full bg-white shadow transition ${enabled ? 'translate-x-5' : 'translate-x-0.5'}`}
                    />
                </button>
            </div>

            <p className="mt-3 min-h-5 text-sm" role="status" aria-live="polite">
                {update.isPending && <span className="text-slate-500">{t('common.saving')}</span>}
                {!update.isPending && saved && (
                    <span className="text-emerald-700">
                        {enabled ? t('settings.notifications.savedOn') : t('settings.notifications.savedOff')}
                    </span>
                )}
                {update.isError && <span className="text-red-700">{t('settings.notifications.saveFailed')}</span>}
            </p>
        </div>
    )
}
