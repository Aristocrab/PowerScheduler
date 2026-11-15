import i18n from 'i18next'
import { initReactI18next } from 'react-i18next'
import { en } from './en'
import { uk } from './uk'

const STORAGE_KEY = 'ps.locale'
export type Locale = 'uk' | 'en'

function readLocale(): Locale {
  try {
    return localStorage.getItem(STORAGE_KEY) === 'en' ? 'en' : 'uk'
  } catch {
    return 'uk'
  }
}

export function setLocale(locale: Locale) {
  try {
    localStorage.setItem(STORAGE_KEY, locale)
  } catch {
    // storage unavailable: the choice just will not persist
  }
  document.documentElement.lang = locale
  void i18n.changeLanguage(locale)
}

const initial = readLocale()
document.documentElement.lang = initial

void i18n.use(initReactI18next).init({
  resources: { uk: { translation: uk }, en: { translation: en } },
  lng: initial,
  fallbackLng: 'uk',
  interpolation: { escapeValue: false },
})

export { i18n }
