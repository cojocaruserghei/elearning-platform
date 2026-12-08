import type { ReactNode } from 'react'
import { GraduationCap } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Link, useLocation } from 'react-router-dom'

import { withReturnTo } from '../../lib/return-to'

interface GuestLayoutProps {
    children: ReactNode
    /** 024: where "Sign up" returns to; the current page by default. */
    signUpReturnTo?: string
    /** 024: no padding around the page, so its sections can run edge to edge. */
    fullWidth?: boolean
    /** 024: rendered after `<main>`, so it is the page's footer landmark. */
    footer?: ReactNode
}

/** The public layout for guests: a header with the logo, a language picker and sign-in links, no sidebar. */
export function GuestLayout({ children, signUpReturnTo, fullWidth = false, footer }: GuestLayoutProps) {
    const { t, i18n } = useTranslation()
    const location = useLocation()
    const returnTo = `${location.pathname}${location.search}`

    return (
        <div className="flex min-h-screen flex-col bg-slate-50">
            <header className="border-b border-slate-200 bg-white">
                <div className="mx-auto flex h-16 w-full max-w-7xl items-center justify-between gap-3 px-5 lg:px-8">
                    <Link
                        to="/"
                        className="flex items-center gap-2 rounded-lg font-semibold text-slate-900 focus:outline-none focus-visible:ring-2 focus-visible:ring-indigo-500"
                    >
                        <span className="flex h-9 w-9 items-center justify-center rounded-lg bg-indigo-600 text-white">
                            <GraduationCap size={20} aria-hidden="true" />
                        </span>
                        <span className="hidden sm:inline">{t('catalog.brand')}</span>
                    </Link>

                    <nav aria-label={t('catalog.guestNavigation')} className="flex items-center gap-2 sm:gap-3">
                        <select
                            aria-label={t('common.language')}
                            value={i18n.resolvedLanguage ?? i18n.language}
                            onChange={(event) => {
                                void i18n.changeLanguage(event.target.value)
                            }}
                            className="rounded-lg border border-slate-200 bg-white px-2 py-2 text-sm text-slate-700 outline-none transition hover:bg-slate-50 focus:border-indigo-500"
                        >
                            <option value="en">English</option>
                            <option value="ro">Română</option>
                            <option value="ru">Русский</option>
                        </select>

                        <Link
                            to={withReturnTo('/login', returnTo)}
                            className="rounded-lg px-3 py-2 text-sm font-medium text-slate-700 hover:bg-slate-100"
                        >
                            {t('catalog.logIn')}
                        </Link>

                        <Link
                            to={withReturnTo('/register', signUpReturnTo ?? returnTo)}
                            className="rounded-lg bg-indigo-600 px-3 py-2 text-sm font-semibold text-white hover:bg-indigo-700"
                        >
                            {t('catalog.signUp')}
                        </Link>
                    </nav>
                </div>
            </header>

            <main className={fullWidth ? 'flex-1' : 'flex-1 px-5 py-8 lg:px-8'}>{children}</main>

            {footer ? <footer className="border-t border-slate-200 bg-white">{footer}</footer> : null}
        </div>
    )
}
