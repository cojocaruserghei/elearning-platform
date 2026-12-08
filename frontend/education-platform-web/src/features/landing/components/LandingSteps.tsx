import { useId } from 'react'
import { BookOpenCheck, UserPlus, Video, type LucideIcon } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router-dom'

import { landingSignUpPath } from '../landing-links'

const STEPS: { key: 'account' | 'enroll' | 'learn', icon: LucideIcon }[] = [
    { key: 'account', icon: UserPlus },
    { key: 'enroll', icon: BookOpenCheck },
    { key: 'learn', icon: Video },
]

/** "How it works" and the closing call (024 contracts/ui.md sections 3 and 4). */
export function LandingSteps() {
    const { t } = useTranslation()
    const stepsId = useId()
    const callId = useId()

    return (
        <>
            <section className="bg-slate-50">
                <div className="mx-auto w-full max-w-7xl px-5 py-16 lg:px-8">
                    <h2 id={stepsId} className="text-center text-2xl font-bold tracking-tight text-slate-900 sm:text-3xl">
                        {t('landing.steps.title')}
                    </h2>

                    <ol aria-labelledby={stepsId} className="mt-10 grid gap-6 sm:grid-cols-3">
                        {STEPS.map(({ key, icon: Icon }, index) => (
                            <li key={key} className="rounded-xl border border-slate-200 bg-white p-6 shadow-sm">
                                <div className="flex items-center gap-3">
                                    <span className="flex h-10 w-10 items-center justify-center rounded-full bg-indigo-100 text-indigo-700">
                                        <Icon size={20} aria-hidden="true" />
                                    </span>
                                    <span aria-hidden="true" className="text-sm font-semibold text-indigo-700">
                                        {index + 1}
                                    </span>
                                </div>
                                <h3 className="mt-4 font-semibold text-slate-900">{t(`landing.steps.${key}.title`)}</h3>
                                <p className="mt-2 text-sm text-slate-600">{t(`landing.steps.${key}.description`)}</p>
                            </li>
                        ))}
                    </ol>
                </div>
            </section>

            <section aria-labelledby={callId} className="mx-auto w-full max-w-7xl px-5 py-16 lg:px-8">
                <div className="rounded-2xl bg-indigo-600 px-6 py-12 text-center text-white sm:px-12">
                    <h2 id={callId} className="text-2xl font-bold tracking-tight sm:text-3xl">
                        {t('landing.cta.title')}
                    </h2>
                    <p className="mx-auto mt-3 max-w-xl text-indigo-100">{t('landing.cta.description')}</p>
                    <Link
                        to={landingSignUpPath}
                        className="mt-8 inline-flex min-h-11 items-center justify-center rounded-lg bg-white px-6 py-3 text-sm font-semibold text-indigo-700 shadow-sm transition hover:bg-indigo-50 focus:outline-none focus-visible:ring-2 focus-visible:ring-white focus-visible:ring-offset-2 focus-visible:ring-offset-indigo-600"
                    >
                        {t('landing.hero.signUp')}
                    </Link>
                </div>
            </section>
        </>
    )
}
