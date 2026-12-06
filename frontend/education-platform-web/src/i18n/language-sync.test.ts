import { describe, expect, it } from 'vitest'

import { browserLanguage, pickLanguage } from './language-sync'

// 014 research R8.

describe('pickLanguage', () => {
    it('prefers the account language', () => {
        expect(pickLanguage('ro', 'ru', ['en-US'])).toBe('ro')
    })

    it('falls back to the saved choice, then the browser, then English', () => {
        expect(pickLanguage(null, 'ru', ['ro-RO'])).toBe('ru')
        expect(pickLanguage(null, null, ['de-DE', 'ro-RO'])).toBe('ro')
        expect(pickLanguage(null, null, ['de-DE'])).toBe('en')
    })

    it('ignores unsupported values', () => {
        expect(pickLanguage('de', 'fr', ['ru'])).toBe('ru')
    })
})

describe('browserLanguage', () => {
    it('matches on the language part', () => {
        expect(browserLanguage(['ru-MD'])).toBe('ru')
        expect(browserLanguage(['fr-FR'])).toBeNull()
    })
})
