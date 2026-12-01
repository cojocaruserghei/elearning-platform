
import i18n from 'i18next'
import { initReactI18next } from 'react-i18next'

import en from './locales/en/translation.json'
import ro from './locales/ro/translation.json'
import ru from './locales/ru/translation.json'

const savedLanguage = localStorage.getItem('education-platform-language')

i18n
    .use(initReactI18next)
    .init({
        resources: {
            en: { translation: en },
            ro: { translation: ro },
            ru: { translation: ru },
        },
        lng: savedLanguage || 'en',
        fallbackLng: 'en',
        supportedLngs: ['en', 'ro', 'ru'],
        interpolation: {
            escapeValue: false,
        },
    })

i18n.on('languageChanged', (language) => {
    localStorage.setItem('education-platform-language', language)
})

export default i18n
