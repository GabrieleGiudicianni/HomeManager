import axios from 'axios'
import { i18n } from '@/i18n'

/**
 * Extracts a user-friendly message from an Axios error, including
 * ASP.NET Core validation problem details.
 */
export function apiErrorMessage(error: unknown, fallback?: string): string {
  if (axios.isAxiosError(error)) {
    const data = error.response?.data as
      | { message?: string; title?: string; errors?: Record<string, string[]> }
      | undefined

    if (data?.errors) {
      const messages = Object.values(data.errors).flat()
      if (messages.length > 0) {
        return messages.join(' ')
      }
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
