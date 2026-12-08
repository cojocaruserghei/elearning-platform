import { useTranslation } from 'react-i18next'

import { useMaterials } from '../hooks/use-materials'
import { MaterialsList } from './MaterialsList'

/**
 * The student's read-only Materials section (012 US2): Clean materials only, no status or Delete. In a tab
 * (021) the heading is for screen readers only and the `#materials` scroll target is dropped.
 */
export function MaterialsSection({ courseId, asTab = false }: { courseId: string; asTab?: boolean }) {
    const { t } = useTranslation()
    const { data, isLoading, isError, refetch } = useMaterials(courseId)

    return (
        <section id={asTab ? undefined : 'materials'} aria-labelledby="materials-heading" className="scroll-mt-20 space-y-3">
            <h3 id="materials-heading" className={asTab ? 'sr-only' : 'text-lg font-semibold text-slate-900'}>
                {t('materials.heading')}
            </h3>

            {isLoading && (
                <div className="space-y-2" aria-busy="true" aria-label={t('common.loading')}>
                    {[0, 1].map(index => <div key={index} className="h-14 animate-pulse rounded-lg bg-slate-100" />)}
                </div>
            )}

            {(isError || (!isLoading && !data)) && (
                <div className="rounded-lg border border-red-200 bg-red-50 p-4 text-sm text-red-700">
                    {t('materials.loadError')}
                    <button type="button" onClick={() => refetch()} className="ml-3 font-medium underline">
                        {t('common.retry')}
                    </button>
                </div>
            )}

            {data && (data.materials.length === 0
                ? <p className="text-sm text-slate-500">{t('materials.empty')}</p>
                : <MaterialsList courseId={courseId} materials={data.materials} staff={false} canDelete={false} />)}
        </section>
    )
}
