
import { Bell, Search, LogOut, UserRound } from 'lucide-react'
import { useLocation } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { useLogout } from '../../features/auth/hooks/use-logout'
import { useCurrentUser } from '../../features/auth/hooks/use-current-user'



const pageTranslations: Record<string, { title: string; subtitle: string }> = {
    '/': {
        title: 'dashboard.title',
        subtitle: 'dashboard.subtitle',
    },
    '/courses': {
        title: 'navigation.courses',
        subtitle: 'pages.courses.subtitle',
    },
    '/catalog': {
        title: 'navigation.catalog',
        subtitle: 'pages.catalog.subtitle',
    },
    '/live-classes': {
        title: 'navigation.liveClasses',
        subtitle: 'pages.liveClasses.subtitle',
    },
    '/schedule': {
        title: 'navigation.schedule',
        subtitle: 'pages.schedule.subtitle',
    },
    '/students': {
        title: 'navigation.students',
        subtitle: 'pages.students.subtitle',
    },
    '/settings': {
        title: 'navigation.settings',
        subtitle: 'pages.settings.subtitle',
    },
}

export function AppHeader() {
    const { t, i18n } = useTranslation()
    const location = useLocation()
    const { data: currentUser, isLoading, isError } = useCurrentUser()

    const currentPage = pageTranslations[location.pathname]
        ?? (location.pathname.startsWith('/catalog/') ? pageTranslations['/catalog'] : pageTranslations['/'])
    const logout = useLogout()

    return (
        <header className="flex h-18 items-center justify-between border-b border-slate-200 bg-white px-5 lg:px-8">
            <div>
                <h1 className="text-lg font-semibold text-slate-900">
                    {t(currentPage.title)}
                </h1>

                <p className="hidden text-xs text-slate-500 sm:block">
                    {t(currentPage.subtitle)}
                </p>
            </div>

            <div className="flex items-center gap-3">
                <div className="hidden items-center gap-2 rounded-lg border border-slate-200 px-3 py-2 md:flex">
                    <Search size={17} className="text-slate-400" />

                    <input
                        type="search"
                        placeholder={t('common.search')}
                        aria-label={t('common.search')}
                        className="w-40 bg-transparent text-sm outline-none placeholder:text-slate-400"
                    />
                </div>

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

                <button
                    type="button"
                    aria-label={t('common.notifications')}
                    className="relative rounded-lg p-2 text-slate-500 hover:bg-slate-100"
                >
                    <Bell size={20} />
                    <span className="absolute right-2 top-2 h-2 w-2 rounded-full bg-indigo-500" />
                </button>

                <div className="flex items-center gap-2 border-l border-slate-200 pl-3">
                    <div className="flex h-9 w-9 items-center justify-center rounded-full bg-indigo-100 text-indigo-700">
                        <UserRound size={18} />
                    </div>

                    <div className="hidden sm:block">
                        <p className="text-sm font-medium text-slate-800">
                            {isLoading
                                ? t('common.loading')
                                : isError
                                    ? t('common.user')
                                    : t('common.user')}
                        </p>

                        <p className="text-sm font-medium text-slate-800">
                            {isLoading
                                ? t('common.loading')
                                : isError || !currentUser
                                    ? t('common.user')
                                    : currentUser.displayName || currentUser.userName || currentUser.email}
                        </p>
                    </div>
                </div>
                <button
                    type="button"
                    onClick={logout}
                    aria-label={t('common.logout')}
                    title={t('common.logout')}
                    className="rounded-lg p-2 text-slate-500 transition hover:bg-slate-100 hover:text-red-600"
                >
                    <LogOut size={18} />
                </button>
            </div>
        </header>
    )
}
