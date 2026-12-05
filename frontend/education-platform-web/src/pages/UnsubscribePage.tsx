import { Link, useSearchParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'

import { ApiError } from '../lib/api-client'
import { useUnsubscribe } from '../features/notifications/hooks/use-notification-preferences'

/**
 * `/unsubscribe?token=…`, public (011 US4, research R10). Nothing changes until the button is clicked,
 * so a mail scanner opening the link doesn't unsubscribe anyone.
 */
export function UnsubscribePage() {
    const { t } = useTranslation()
    const [searchParams] = useSearchParams()
    const token = searchParams.get('token') ?? ''
    const unsubscribe = useUnsubscribe()

    const failure = unsubscribe.error instanceof ApiError && unsubscribe.error.status === 429
        ? t('unsubscribe.tooMany')
        : unsubscribe.error instanceof ApiError && unsubscribe.error.status === 400
            ? t('unsubscribe.invalid')
            : unsubscribe.isError
                ? t('common.unexpectedError')
                : null

    return (
        <div className="flex min-h-screen items-center justify-center bg-slate-50 px-4 py-12">
            <main className="w-full max-w-md rounded-2xl border border-slate-200 bg-white p-8 shadow-sm">
                <h1 className="text-2xl font-bold tracking-tight text-slate-900">{t('unsubscribe.title')}</h1>

                {unsubscribe.isSuccess ? (
                    <div role="status" className="mt-4 space-y-4">
                        <p className="text-sm text-slate-700">{t('unsubscribe.done')}</p>
                        <Link
                            to="/settings"
                            className="inline-block text-sm font-medium text-indigo-700 hover:text-indigo-800"
                        >
                            {t('unsubscribe.toSettings')}
                        </Link>
                    </div>
                ) : !token ? (
                    <p className="mt-4 text-sm text-red-700" role="alert">{t('unsubscribe.invalid')}</p>
                ) : (
                    <div className="mt-4 space-y-5">
                        <p className="text-sm text-slate-600">{t('unsubscribe.question')}</p>

                        {failure && <p className="text-sm text-red-700" role="alert">{failure}</p>}

                        <button
                            type="button"
                            disabled={unsubscribe.isPending}
                            onClick={() => unsubscribe.mutate(token)}
                            className="w-full rounded-lg bg-indigo-600 px-4 py-2.5 text-sm font-semibold text-white hover:bg-indigo-700 disabled:cursor-not-allowed disabled:opacity-60"
                        >
                            {unsubscribe.isPending ? t('common.saving') : t('unsubscribe.confirm')}
                        </button>
                    </div>
                )}
            </main>
        </div>
    )
}
