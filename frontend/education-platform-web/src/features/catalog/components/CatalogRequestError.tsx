import { useTranslation } from 'react-i18next'

import { ApiError } from '../../../lib/api-client'

interface CatalogRequestErrorProps {
    error: unknown
    onRetry: () => void
}

/** The network-error and 429 messages shared by the catalog pages (006 Frontend Experience). */
export function CatalogRequestError({ error, onRetry }: CatalogRequestErrorProps) {
    const { t } = useTranslation()
    const tooManyRequests = error instanceof ApiError && error.status === 429

    return (
        <div role="alert" className="rounded-xl border border-red-200 bg-red-50 p-6">
            <p className="font-medium text-red-800">
                {tooManyRequests ? t('catalog.tooManyRequests') : t('catalog.loadError')}
            </p>

            <button
                type="button"
                onClick={onRetry}
                className="mt-4 rounded-lg bg-red-700 px-4 py-2 text-sm font-medium text-white hover:bg-red-800"
            >
                {t('common.retry')}
            </button>
        </div>
    )
}
