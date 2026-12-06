import { NavLink } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { BookOpen } from 'lucide-react'

import { useCurrentUser } from '../../features/auth/hooks/use-current-user'
import { useMyInvitations } from '../../features/invitations/hooks/use-my-invitations'
import { settingsNavigationItem } from './navigation'
import { getNavigationLabelKey, getVisibleNavigationItems } from './visible-navigation'

export function AppSidebar() {
    const { t } = useTranslation()
    const { data: currentUser } = useCurrentUser()
    const { data: invitations } = useMyInvitations()
    const invitationCount = invitations?.length ?? 0

    const userRoles = currentUser?.roles ?? []

    const visibleNavigationItems = getVisibleNavigationItems(userRoles)

    const showSettings = settingsNavigationItem.roles.some(role =>
        userRoles.includes(role),
    )

    return (
        <aside className="flex w-full shrink-0 flex-col border-b border-slate-200 bg-white lg:min-h-screen lg:w-64 lg:border-r lg:border-b-0">
            <div className="flex h-18 items-center border-b border-slate-200 px-6">
                <div className="flex items-center gap-2">
                    <div className="flex h-9 w-9 items-center justify-center rounded-lg bg-indigo-600 text-white">
                        <BookOpen size={20} />
                    </div>

                    <span className="text-lg font-bold text-slate-900">
                        EduPlatform
                    </span>
                </div>
            </div>

            <nav className="flex-1 space-y-1 p-4">
                {visibleNavigationItems.map(item => {
                    const { path, icon: Icon, end } = item

                    return (
                        <NavLink
                            key={path}
                            to={path}
                            end={end}
                            className={({ isActive }) =>
                                [
                                    'flex items-center gap-3 rounded-lg px-3 py-2.5 text-sm font-medium transition-colors',
                                    isActive
                                        ? 'bg-indigo-50 text-indigo-700'
                                        : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900',
                                ].join(' ')
                            }
                        >
                            <Icon size={19} />
                            <span className="flex-1">{t(getNavigationLabelKey(item, userRoles))}</span>
                            {path === '/invitations' && invitationCount > 0 && (
                                <span
                                    className="rounded-full bg-indigo-600 px-2 py-0.5 text-xs font-semibold text-white"
                                    aria-label={t('invitations.mine.count', { count: invitationCount })}
                                >
                                    {invitationCount}
                                </span>
                            )}
                        </NavLink>
                    )
                })}
            </nav>

            {showSettings && (
                <div className="border-t border-slate-200 p-4">
                    <NavLink
                        to={settingsNavigationItem.path}
                        className={({ isActive }) =>
                            [
                                'flex items-center gap-3 rounded-lg px-3 py-2.5 text-sm font-medium transition-colors',
                                isActive
                                    ? 'bg-indigo-50 text-indigo-700'
                                    : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900',
                            ].join(' ')
                        }
                    >
                        <settingsNavigationItem.icon size={19} />
                        <span>{t(settingsNavigationItem.labelKey)}</span>
                    </NavLink>
                </div>
            )}
        </aside>
    )
}
