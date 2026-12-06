import { useTranslation } from 'react-i18next'

import { useFaq } from '../hooks/use-faq'
import { FaqAccordion } from './FaqAccordion'

/** The student's FAQ section (012 US4), below Materials; `?tab=faq` scrolls here. */
export function FaqSection({ courseId }: { courseId: string }) {
    const { t } = useTranslation()
    const { data, isLoading, isError, refetch } = useFaq(courseId)

    return (
        <section id="faq" aria-labelledby="faq-heading" className="scroll-mt-20 space-y-3">
            <h3 id="faq-heading" className="text-lg font-semibold text-slate-900">{t('faq.heading')}</h3>

            {isLoading && (
                <div className="space-y-2" aria-busy="true" aria-label={t('common.loading')}>
                    {[0, 1].map(index => <div key={index} className="h-12 animate-pulse rounded-lg bg-slate-100" />)}
                </div>
            )}

            {(isError || (!isLoading && !data)) && (
                <div className="rounded-lg border border-red-200 bg-red-50 p-4 text-sm text-red-700">
                    {t('faq.loadError')}
                    <button type="button" onClick={() => refetch()} className="ml-3 font-medium underline">
                        {t('common.retry')}
                    </button>
                </div>
            )}

            {data && (data.items.length === 0
                ? <p className="text-sm text-slate-500">{t('faq.empty')}</p>
                : <FaqAccordion items={data.items} />)}
        </section>
    )
}
