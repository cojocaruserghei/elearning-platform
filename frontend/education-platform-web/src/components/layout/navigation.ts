import {
    BookOpen,
    CalendarDays,
    LayoutDashboard,
    Library,
    Settings,
    Users,
    Video,
} from 'lucide-react'

import type { LucideIcon } from 'lucide-react'

export type UserRole = 'Admin' | 'Teacher' | 'Student'

export interface NavigationItem {
    labelKey: string
    path: string
    icon: LucideIcon
    end?: boolean
    roles: UserRole[]
}

export const navigationItems: NavigationItem[] = [
    {
        labelKey: 'navigation.dashboard',
        path: '/',
        icon: LayoutDashboard,
        end: true,
        roles: ['Admin', 'Teacher', 'Student'],
    },
    {
        labelKey: 'navigation.courses',
        path: '/courses',
        icon: BookOpen,
        roles: ['Admin', 'Teacher', 'Student'],
    },
    {
        labelKey: 'navigation.catalog',
        path: '/catalog',
        icon: Library,
        roles: ['Admin', 'Teacher', 'Student'],
    },
    {
        labelKey: 'navigation.liveClasses',
        path: '/live-classes',
        icon: Video,
        roles: ['Admin', 'Teacher', 'Student'],
    },
    {
        labelKey: 'navigation.schedule',
        path: '/schedule',
        icon: CalendarDays,
        roles: ['Admin', 'Teacher', 'Student'],
    },
    {
        labelKey: 'navigation.students',
        path: '/students',
        icon: Users,
        roles: ['Admin', 'Teacher'],
    },
]

export const settingsNavigationItem: NavigationItem = {
    labelKey: 'navigation.settings',
    path: '/settings',
    icon: Settings,
    roles: ['Admin', 'Teacher', 'Student'],
}
