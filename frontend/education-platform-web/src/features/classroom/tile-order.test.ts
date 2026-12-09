import { describe, expect, it } from 'vitest'

import { orderTiles, pageCount, stageTiles, tilesOnPage, TILES_PER_PAGE, type OrderableTile } from './tile-order'

function tile(key: string, joinedAt: number, extra: Partial<OrderableTile> = {}): OrderableTile {
    return { key, joinedAt, isScreenShare: false, isTeacher: false, ...extra }
}

describe('orderTiles', () => {
    it('puts the screen share first, then the teacher, then others by join time', () => {
        const ordered = orderTiles([
            tile('late-student', 30),
            tile('teacher', 50, { isTeacher: true }),
            tile('early-student', 10),
            tile('screen', 40, { isScreenShare: true, isTeacher: true }),
        ])

        expect(ordered.map(item => item.key)).toEqual(['screen', 'teacher', 'early-student', 'late-student'])
    })

    it('does not change the input', () => {
        const input = [tile('b', 2), tile('a', 1)]
        orderTiles(input)

        expect(input.map(item => item.key)).toEqual(['b', 'a'])
    })
})

describe('paging', () => {
    const tiles = Array.from({ length: 20 }, (_, index) => tile(`t${index}`, index))

    it('shows 9 tiles a page', () => {
        expect(TILES_PER_PAGE).toBe(9)
        expect(pageCount(tiles.length)).toBe(3)
        expect(tilesOnPage(tiles, 0)).toHaveLength(9)
        expect(tilesOnPage(tiles, 2).map(item => item.key)).toEqual(['t18', 't19'])
    })

    it('keeps one page when there are no tiles and clamps an old page number', () => {
        expect(pageCount(0)).toBe(1)
        expect(tilesOnPage(tiles, 7).map(item => item.key)).toEqual(['t18', 't19'])
    })
})

describe('stageTiles', () => {
    const candidate = (key: string, extra: { isTeacher?: boolean, isScreenShare?: boolean, isApproved?: boolean } = {}) =>
        ({ key, isTeacher: false, isScreenShare: false, isApproved: false, ...extra })

    it('keeps the teacher, screen shares and allowed students, and leaves the other students off', () => {
        const kept = stageTiles([
            candidate('teacher', { isTeacher: true }),
            candidate('waiting-student'),
            candidate('allowed-student', { isApproved: true }),
            candidate('teacher-screen', { isTeacher: true, isScreenShare: true }),
            candidate('student-screen', { isScreenShare: true, isApproved: true }),
        ])

        expect(kept.map(item => item.key)).toEqual(['teacher', 'allowed-student', 'teacher-screen', 'student-screen'])
    })

    it('shows no student before the teacher allows one', () => {
        expect(stageTiles([candidate('a'), candidate('b')])).toEqual([])
    })
})
