import { watch } from 'vue'
import { createI18n } from 'vue-i18n'
import en from './locales/en'
import it from './locales/it'

export const SUPPORTED_LOCALES = ['it', 'en'] as const

export type AppLocale = (typeof SUPPORTED_LOCALES)[number]

const STORAGE_KEY = 'homeManager.locale'

function isSupportedLocale(value: unknown): value is AppLocale {
  return typeof value === 'string' && (SUPPORTED_LOCALES as readonly string[]).includes(value)
}

/** Saved preference first, then the browser language, falling back to English. */
function detectInitialLocale(): AppLocale {
  const stored = localStorage.getItem(STORAGE_KEY)

  if (isSupportedLocale(stored)) {
    return stored
  }

  return navigator.language?.toLowerCase().startsWith('it') ? 'it' : 'en'
}

export const i18n = createI18n({
  legacy: false,
  locale: detectInitialLocale(),
  fallbackLocale: 'en',
  messages: { it, en },
})

watch(
  i18n.global.locale,
  (locale) => {
    localStorage.setItem(STORAGE_KEY, locale)
    document.documentElement.lang = locale
  },
  { immediate: true },
)

/** Maps an app locale to a BCP 47 tag usable with Intl formatters. */
export function intlLocale(locale: string): string {
  return locale === 'it' ? 'it-IT' : 'en-GB'
}

export function setLocale(locale: AppLocale): void {
  i18n.global.locale.value = locale
}
