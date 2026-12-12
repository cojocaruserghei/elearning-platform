
import { Search, LogOut } from 'lucide-react'
import { useLocation } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { useLogout } from '../../features/auth/hooks/use-logout'
import { useCurrentUser } from '../../features/auth/hooks/use-current-user'
import { NotificationBell } from '../../features/notifications/components/NotificationBell'
import { useSavePreferredLanguage } from '../../features/profiles/hooks/use-profile-mutations'
import type { Language } from '../../features/profiles/types'
import { useLanguageSync } from '../../i18n/language-sync'
import { Avatar } from '../ui/Avatar'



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
        title: 'navigation.liveNow',
        subtitle: 'pages.liveNow.subtitle',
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
    '/users': {
        title: 'navigation.users',
        subtitle: 'pages.users.subtitle',
    },
    '/notifications': {
        title: 'notifications.page.title',
        subtitle: 'notifications.page.description',
    },
}

const adminPageTranslations: Record<string, { title: string; subtitle: string }> = {
    // 028: the Admin's dashboard, at both of its addresses.
    '/': {
        title: 'dashboard.title',
        subtitle: 'adminDashboard.subtitle',
    },
    '/admin/dashboard': {
        title: 'dashboard.title',
        subtitle: 'adminDashboard.subtitle',
    },
    '/courses': {
        title: 'navigation.allCourses',
        subtitle: 'pages.allCourses.subtitle',
    },
    // 018 FR-001: Admins keep "Live Classes".
    '/live-classes': {
        title: 'navigation.liveClasses',
        subtitle: 'pages.liveClasses.subtitle',
    },
}

export function AppHeader() {
    const { t, i18n } = useTranslation()
    const location = useLocation()
    const { data: currentUser, isLoading, isError } = useCurrentUser()

    const isAdmin = Boolean(currentUser?.roles.includes('Admin'))

    // 016 US1: Admins see "Courses" rather than "My Courses".
    const adminPage = isAdmin ? adminPageTranslations[location.pathname] : undefined
    // 016 US3: the view-only screen of a live session.
    const watchPage = isAdmin && location.pathname.startsWith('/live-classes/')
        ? { title: 'liveClasses.watch.pageTitle', subtitle: 'liveClasses.watch.pageSubtitle' }
        : undefined
    const currentPage = adminPage
        ?? watchPage
        ?? pageTranslations[location.pathname]
        ?? (location.pathname.startsWith('/catalog/') ? pageTranslations['/catalog'] : undefined)
        ?? (location.pathname.startsWith('/users/') ? pageTranslations['/users'] : pageTranslations['/'])
    const logout = useLogout()
    const saveLanguage = useSavePreferredLanguage()
    useLanguageSync()

    const userName = currentUser
        ? currentUser.displayName || currentUser.userName || currentUser.email
        : t('common.user')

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
                        const language = event.target.value as Language
                        void i18n.changeLanguage(language)
                        // Signed-in users keep the choice on their account (014 research R8).
                        if (currentUser) {
                            saveLanguage.mutate(language)
                        }
                    }}
                    className="rounded-lg border border-slate-200 bg-white px-2 py-2 text-sm text-slate-700 outline-none transition hover:bg-slate-50 focus:border-indigo-500"
                >
                    <option value="en">English</option>
                    <option value="ro">Română</option>
                    <option value="ru">Русский</option>
                </select>

                <NotificationBell />

                <div className="flex items-center gap-2 border-l border-slate-200 pl-3">
                    <Avatar name={userName} avatarUrl={currentUser?.avatarUrl ?? null} size="sm" decorative />

                    <div className="hidden sm:block">
                        <p className="text-sm font-medium text-slate-800">
                            {isLoading ? t('common.loading') : isError ? t('common.user') : userName}
                        </p>
                    </div>
                </div>
                <button
                    type="button"
                    onClick={() => void logout()}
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
