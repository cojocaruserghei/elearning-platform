import {
    BookOpen,
    CalendarDays,
    LayoutDashboard,
    Library,
    Mail,
    Settings,
    UserCog,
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
    // 016: a user holding any of these roles never sees the item, even with an allowed role.
    excludedRoles?: UserRole[]
    // 016: a different label for a role; the Admin label wins (BR-003).
    labelKeyByRole?: Partial<Record<UserRole, string>>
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
        // 016 US1: Admins see every course under "Courses".
        labelKeyByRole: { Admin: 'navigation.allCourses' },
    },
    {
        labelKey: 'navigation.catalog',
        path: '/catalog',
        icon: Library,
        roles: ['Admin', 'Teacher', 'Student'],
        // 016 FR-007: Admins have one Courses list.
        excludedRoles: ['Admin'],
    },
    {
        // 008 US3: shows the count of usable invitations.
        labelKey: 'navigation.invitations',
        path: '/invitations',
        icon: Mail,
        roles: ['Student'],
    },
    {
        labelKey: 'navigation.liveNow',
        path: '/live-classes',
        icon: Video,
        roles: ['Admin', 'Teacher', 'Student'],
        // 018 FR-001: "Live Now" for Teachers and Students; Admins keep their 016 "Live Classes" page.
        labelKeyByRole: { Admin: 'navigation.liveClasses' },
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
        // 016 US4: never for Admins, even Admins who also teach (BR-003).
        excludedRoles: ['Admin'],
    },
    {
        // 014 US2: every account, for Admins.
        labelKey: 'navigation.users',
        path: '/users',
        icon: UserCog,
        roles: ['Admin'],
    },
]

export const settingsNavigationItem: NavigationItem = {
    labelKey: 'navigation.settings',
    path: '/settings',
    icon: Settings,
    roles: ['Admin', 'Teacher', 'Student'],
}
