import axios from 'axios'
import { i18n } from '@/i18n'

interface ApiErrorItem {
  code?: string
  message?: string
}

interface ApiErrorBody {
  code?: string
  message?: string
  title?: string
  errors?: ApiErrorItem[] | Record<string, string[]>
}

/** Translates a stable error code, or returns null when the code is unknown. */
function translateCode(code: string | undefined): string | null {
  if (!code) {
    return null
  }

  const key = `errors.codes.${code}`

  return i18n.global.te(key) ? i18n.global.t(key) : null
}

/**
 * Extracts a user-friendly message from an Axios error. Stable error codes sent
 * by the API are translated; unknown codes fall back to the English message
 * provided by the server.
 */
export function apiErrorMessage(error: unknown, fallback?: string): string {
  if (axios.isAxiosError(error)) {
    const data = error.response?.data as ApiErrorBody | undefined

    // Validation errors: either a list of { code, message } items or the
    // field -> messages dictionary produced by ASP.NET model validation.
    if (Array.isArray(data?.errors)) {
      const messages = data.errors
        .map((item) => translateCode(item.code) ?? item.message)
        .filter((message): message is string => Boolean(message))

      if (messages.length > 0) {
        return messages.join(' ')
      }
    } else if (data?.errors) {
      const messages = Object.values(data.errors)
        .flat()
        .map((message) => translateCode(message) ?? message)
        .filter((message) => message.length > 0)

      if (messages.length > 0) {
        return messages.join(' ')
      }
    }

    const translated = translateCode(data?.code)

    if (translated) {
      return translated
    }

    if (data?.message) {
      return data.message
    }

    if (data?.title) {
      return data.title
    }

    if (error.response?.status === 401) {
      return i18n.global.t('errors.unauthorized')
    }
  }

  return fallback ?? i18n.global.t('errors.generic')
}
