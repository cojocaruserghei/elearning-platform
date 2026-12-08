import { describe, expect, it } from 'vitest'

import { PLACEHOLDER_COLORS, coverPlaceholder } from './cover-placeholder'

// 019 FR-010, contracts/ui.md "CoverPlaceholder".

describe('coverPlaceholder', () => {
    it('takes up to two initials of the title', () => {
        expect(coverPlaceholder('Intro to algebra').initials).toBe('IT')
        expect(coverPlaceholder('chemistry').initials).toBe('C')
        expect(coverPlaceholder('   ').initials).toBe('?')
    })

    it('gives the same title the same colour', () => {
        expect(coverPlaceholder('Biology 101').color).toBe(coverPlaceholder('Biology 101').color)
        expect(coverPlaceholder('Biology 101').color).toBe(coverPlaceholder('  biology 101 ').color)
    })

    it('picks a colour from the palette', () => {
        for (const title of ['A', 'Physics', 'Русский язык', 'Limba română', 'History of art']) {
            expect(PLACEHOLDER_COLORS).toContain(coverPlaceholder(title).color)
        }
    })

    it('spreads titles over more than one colour', () => {
        const colors = new Set(['Math', 'Physics', 'Chemistry', 'Biology', 'History', 'Art', 'Music', 'Drama']
            .map(title => coverPlaceholder(title).color))

        expect(colors.size).toBeGreaterThan(1)
    })
})
