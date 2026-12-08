import { BookOpen } from 'lucide-react'
import { describe, expect, it } from 'vitest'

import { navigationItems } from './navigation'
import { getNavigationLabelKey, getVisibleNavigationItems } from './visible-navigation'

import type { NavigationItem } from './navigation'

const paths = (roles: string[]) => getVisibleNavigationItems(roles).map(item => item.path)

describe('getVisibleNavigationItems', () => {
    it('shows Admins Courses but not Browse courses or Students', () => {
        const visible = paths(['Admin'])

        expect(visible).toContain('/courses')
        expect(visible).toContain('/live-classes')
        expect(visible).toContain('/users')
        expect(visible).not.toContain('/catalog')
        expect(visible).not.toContain('/students')
    })

    it('shows Teachers Browse courses and Students', () => {
        const visible = paths(['Teacher'])

        expect(visible).toContain('/catalog')
        expect(visible).toContain('/students')
        expect(visible).not.toContain('/users')
    })

    it('shows Students their invitations and no Students page', () => {
        const visible = paths(['Student'])

        expect(visible).toContain('/invitations')
        expect(visible).toContain('/catalog')
        expect(visible).not.toContain('/students')
    })

    it('lets the Admin rule win for an Admin who is also a Teacher', () => {
        const visible = paths(['Admin', 'Teacher'])

        expect(visible).not.toContain('/students')
        expect(visible).not.toContain('/catalog')
        expect(visible).toContain('/users')
    })

    it('hides an item whose excluded role the user holds', () => {
        const item: NavigationItem = {
            labelKey: 'x',
            path: '/x',
            icon: BookOpen,
            roles: ['Teacher'],
            excludedRoles: ['Student'],
        }

        expect(getVisibleNavigationItems(['Teacher'], [item])).toHaveLength(1)
        expect(getVisibleNavigationItems(['Teacher', 'Student'], [item])).toHaveLength(0)
    })
})

describe('getNavigationLabelKey', () => {
    const courses = navigationItems.find(item => item.path === '/courses')!

    it('labels Courses "Courses" for Admins', () => {
        expect(getNavigationLabelKey(courses, ['Admin'])).toBe('navigation.allCourses')
        expect(getNavigationLabelKey(courses, ['Teacher', 'Admin'])).toBe('navigation.allCourses')
    })

    it('keeps "My Courses" for Teachers and Students', () => {
        expect(getNavigationLabelKey(courses, ['Teacher'])).toBe('navigation.courses')
        expect(getNavigationLabelKey(courses, ['Student'])).toBe('navigation.courses')
    })

    // 018 FR-001.
    it('labels the live page "Live Now" for Teachers and Students and "Live Classes" for Admins', () => {
        const live = navigationItems.find(item => item.path === '/live-classes')!

        expect(getNavigationLabelKey(live, ['Teacher'])).toBe('navigation.liveNow')
        expect(getNavigationLabelKey(live, ['Student'])).toBe('navigation.liveNow')
        expect(getNavigationLabelKey(live, ['Teacher', 'Student'])).toBe('navigation.liveNow')
        expect(getNavigationLabelKey(live, ['Admin'])).toBe('navigation.liveClasses')
        expect(getNavigationLabelKey(live, ['Admin', 'Teacher'])).toBe('navigation.liveClasses')
    })
})
