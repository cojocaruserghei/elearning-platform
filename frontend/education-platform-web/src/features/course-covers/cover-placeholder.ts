import { initialsOf } from '../../components/ui/avatar-initials'

/**
 * The placeholder colours (contracts/ui.md "CoverPlaceholder"). Each is dark enough for white text to
 * meet WCAG AA (at least 4.5:1).
 */
export const PLACEHOLDER_COLORS = [
    '#4338ca', // indigo-700
    '#1d4ed8', // blue-700
    '#0f766e', // teal-700
    '#047857', // emerald-700
    '#92400e', // amber-800
    '#be123c', // rose-700
    '#6d28d9', // violet-700
    '#334155', // slate-700
] as const

/** A stable 32-bit FNV-1a hash, so the same title always gets the same colour. */
function hash(text: string): number {
    let value = 0x811c9dc5

    for (let i = 0; i < text.length; i++) {
        value ^= text.charCodeAt(i)
        value = Math.imul(value, 0x01000193) >>> 0
    }

    return value
}

/** Up to two initials of the title and its colour. */
export function coverPlaceholder(title: string): { initials: string, color: string } {
    const normalized = title.trim().toLowerCase()

    return {
        initials: initialsOf(title),
        color: PLACEHOLDER_COLORS[hash(normalized) % PLACEHOLDER_COLORS.length]!,
    }
}
