import { describe, expect, it } from 'vitest'

import { axisTicks } from './chart-scale'

describe('axisTicks', () => {
    it.each([
        [0, [0, 1]],
        [1, [0, 1]],
        [5, [0, 1, 2, 3, 4, 5]],
        [6, [0, 2, 4, 6]],
        [23, [0, 5, 10, 15, 20, 25]],
        [99, [0, 20, 40, 60, 80, 100]],
        [12_345, [0, 5000, 10_000, 15_000]],
    ])('covers %i with round whole numbers', (max, ticks) => {
        expect(axisTicks(max)).toEqual(ticks)
    })
})
