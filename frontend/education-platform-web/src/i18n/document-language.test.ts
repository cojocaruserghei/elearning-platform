import i18n from 'i18next'
import { afterEach, describe, expect, it } from 'vitest'

import './index'

// 024 FR-012: <html lang> follows the chosen language, so screen readers use the right voice.
describe('document language', () => {
    afterEach(async () => {
        await i18n.changeLanguage('en')
    })

    it('follows a language change', async () => {
        await i18n.changeLanguage('ru')
        expect(document.documentElement.lang).toBe('ru')

        await i18n.changeLanguage('ro')
        expect(document.documentElement.lang).toBe('ro')
    })
})
