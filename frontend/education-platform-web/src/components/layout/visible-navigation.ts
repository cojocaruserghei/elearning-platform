import { navigationItems } from './navigation'

import type { NavigationItem, UserRole } from './navigation'

// 016 research R8: an item shows when the user has one of its roles and none of its excluded roles.
export function isNavigationItemVisible(item: NavigationItem, roles: readonly string[]): boolean {
    const hasAllowedRole = item.roles.some(role => roles.includes(role))
    const hasExcludedRole = (item.excludedRoles ?? []).some(role => roles.includes(role))

    return hasAllowedRole && !hasExcludedRole
}

export function getVisibleNavigationItems(
    roles: readonly string[],
    items: readonly NavigationItem[] = navigationItems,
): NavigationItem[] {
    return items.filter(item => isNavigationItemVisible(item, roles))
}

// The Admin label wins over any other role's label (BR-003).
const labelRolePriority: UserRole[] = ['Admin', 'Teacher', 'Student']

export function getNavigationLabelKey(item: NavigationItem, roles: readonly string[]): string {
    for (const role of labelRolePriority) {
        const labelKey = item.labelKeyByRole?.[role]

        if (labelKey && roles.includes(role)) {
            return labelKey
        }
    }

    return item.labelKey
}
