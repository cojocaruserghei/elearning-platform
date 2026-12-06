
import i18n from 'i18next'
import { initReactI18next } from 'react-i18next'

import en from './locales/en/translation.json'
import ro from './locales/ro/translation.json'
import ru from './locales/ru/translation.json'
import { LANGUAGE_STORAGE_KEY, pickLanguage } from './language-sync'

// Before sign-in: the saved choice, else the browser language, else English (014 research R8).
const initialLanguage = pickLanguage(
    null,
    localStorage.getItem(LANGUAGE_STORAGE_KEY),
    navigator.languages ?? [navigator.language],
)

i18n
    .use(initReactI18next)
    .init({
        resources: {
            en: { translation: en },
            ro: { translation: ro },
            ru: { translation: ru },
        },
        lng: initialLanguage,
        fallbackLng: 'en',
        supportedLngs: ['en', 'ro', 'ru'],
        interpolation: {
            escapeValue: false,
        },
    })

i18n.on('languageChanged', (language) => {
    localStorage.setItem(LANGUAGE_STORAGE_KEY, language)
})

export default i18n
