import { describe, expect, it } from 'vitest'

import en from '../../i18n/locales/en/translation.json'
import ro from '../../i18n/locales/ro/translation.json'
import ru from '../../i18n/locales/ru/translation.json'

const PLURAL = /_(one|few|many|other)$/

function keys(value: object, prefix = ''): string[] {
    return Object.entries(value).flatMap(([key, child]) =>
        typeof child === 'object' && child !== null
            ? keys(child as object, `${prefix}${key}.`)
            : [`${prefix}${key}`])
}

// Languages have different plural forms, so those are compared by their base key.
const baseKeys = (value: object) => [...new Set(keys(value).map(key => key.replace(PLURAL, '')))].sort()

// 028 FR-014.
describe('admin dashboard translations', () => {
    it.each([['ro', ro], ['ru', ru]])('has the same keys in %s as in en', (_, translation) => {
        expect(baseKeys(translation.adminDashboard)).toEqual(baseKeys(en.adminDashboard))
    })

    it.each([['en', en], ['ro', ro], ['ru', ru]])('has every plural form of %s', (language, translation) => {
        const forms = new Intl.PluralRules(language).resolvedOptions().pluralCategories
        const all = keys(translation.adminDashboard)

        for (const key of new Set(all.filter(name => PLURAL.test(name)).map(name => name.replace(PLURAL, '')))) {
            expect(forms.filter(form => !all.includes(`${key}_${form}`)), key).toEqual([])
        }
    })
})
