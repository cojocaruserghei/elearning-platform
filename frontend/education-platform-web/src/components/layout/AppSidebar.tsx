import {
    BookOpen,
    CalendarDays,
    GraduationCap,
    LayoutDashboard,
    Settings,
    Users,
    Video,
} from 'lucide-react'
import { useTranslation } from 'react-i18next'

// const navigation = [
//     { label: 'Dashboard', icon: LayoutDashboard, active: true },
//     { label: 'My Courses', icon: BookOpen },
//     { label: 'Live Classes', icon: Video },
//     { label: 'Schedule', icon: CalendarDays },
//     { label: 'Students', icon: Users },
// ]

export function AppSidebar() {
    const { t } = useTranslation()
    const navigationItems = [
        { label: t('navigation.dashboard'), href: '/', icon: LayoutDashboard, active: true },
        { label: t('navigation.courses'), href: '/courses', icon: BookOpen },
        { label: t('navigation.liveClasses'), href: '/live-classes', icon: Video },
        { label: t('navigation.schedule'), href: '/schedule', icon: CalendarDays },
        { label: t('navigation.students'), href: '/students', icon: Users },
    ]
    return (
        <aside className="flex w-full shrink-0 flex-col bg-slate-950 text-slate-300 lg:min-h-screen lg:w-64">
            <div className="flex h-18 items-center gap-3 px-6">
                <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-indigo-500 text-white">
                    <GraduationCap size={22} />
                </div>
                <span className="text-lg font-semibold tracking-tight text-white">
          EduPlatform
        </span>
            </div>

            <div className="px-4 pb-3 pt-5">
                <p className="px-3 text-xs font-semibold uppercase tracking-wider text-slate-500">
                    Workspace
                </p>

                <nav className="mt-3 flex gap-1 overflow-x-auto lg:flex-col">
                    {navigationItems.map(({ label, icon: Icon, active }) => (
                        <a
                            key={label}
                            href="#"
                            className={`flex shrink-0 items-center gap-3 rounded-lg px-3 py-2.5 text-sm font-medium transition ${
                                active
                                    ? 'bg-indigo-500/15 text-indigo-300'
                                    : 'text-slate-400 hover:bg-slate-800 hover:text-white'
                            }`}
                        >
                            <Icon size={19} />
                            {label}
                        </a>
                    ))}
                </nav>
            </div>

            <div className="mt-auto hidden p-4 lg:block">
                <a
                    href="#"
                    className="flex items-center gap-3 rounded-lg px-3 py-2.5 text-sm text-slate-400 transition hover:bg-slate-800 hover:text-white"
                >
                    <Settings size={19} />
                    {t('navigation.settings')}
                </a>
            </div>
        </aside>
    )
}
