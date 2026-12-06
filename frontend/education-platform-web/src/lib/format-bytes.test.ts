import { describe, expect, it } from 'vitest'

import { formatBytes } from './format-bytes'

const nbsp = '\u00a0'

describe('formatBytes', () => {
    it.each([
        [0, `0${nbsp}B`],
        [512, `512${nbsp}B`],
        [1536, `1.5${nbsp}KB`],
        [25 * 1024 * 1024, `25${nbsp}MB`],
        [1024 ** 3, `1${nbsp}GB`],
        [5 * 1024 ** 4, `5,120${nbsp}GB`],
    ])('formats %d bytes in English', (bytes, expected) => {
        expect(formatBytes(bytes, 'en')).toBe(expected)
    })

    it('moves up a unit when rounding reaches 1024', () => {
        expect(formatBytes(1024 ** 3 - 2578, 'en')).toBe(`1${nbsp}GB`)
        expect(formatBytes(1024 * 1024 - 10, 'en')).toBe(`1${nbsp}MB`)
    })

    it('uses the decimal comma in Romanian', () => {
        expect(formatBytes(1.5 * 1024 * 1024, 'ro')).toBe(`1,5${nbsp}MB`)
    })

    it('uses Russian unit names', () => {
        expect(formatBytes(1.5 * 1024 * 1024, 'ru')).toBe(`1,5${nbsp}МБ`)
        expect(formatBytes(2048, 'ru')).toBe(`2${nbsp}КБ`)
        expect(formatBytes(3 * 1024 ** 3, 'ru')).toBe(`3${nbsp}ГБ`)
    })

    it('falls back to English units for another language', () => {
        expect(formatBytes(1024, 'de')).toBe(`1${nbsp}KB`)
    })
})
