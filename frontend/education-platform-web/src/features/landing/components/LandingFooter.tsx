import { useTranslation } from 'react-i18next'

/** The landing page's footer, shown by `GuestLayout` after `<main>` (024 contracts/ui.md section 5). */
export function LandingFooter() {
    const { t } = useTranslation()

    return (
        <div className="mx-auto w-full max-w-7xl px-5 py-6 text-sm text-slate-500 lg:px-8">
            {t('landing.footer.copyright', { year: new Date().getFullYear(), brand: t('catalog.brand') })}
        </div>
    )
}
