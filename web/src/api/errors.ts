import axios from 'axios'

/**
 * Extracts a user-friendly message from an Axios error, including
 * ASP.NET Core validation problem details.
 */
export function apiErrorMessage(
  error: unknown,
  fallback = 'Si è verificato un errore. Riprova.',
): string {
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
      return 'Credenziali non valide.'
    }
  }

  return fallback
}
