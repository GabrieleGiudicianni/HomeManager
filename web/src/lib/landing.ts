import { api } from '@/api/client'
import type { HouseSummary } from '@/api/types'

export type LandingRoute =
  | { name: 'dashboard' }
  | { name: 'houses' }
  | { name: 'house'; params: { id: string } }

/**
 * Chooses where an authenticated user should land:
 * a single house opens directly, no houses go to house management, and
 * multiple houses keep the dashboard with the agenda across all of them.
 */
export async function resolveLandingRoute(): Promise<LandingRoute> {
  try {
    const { data } = await api.get<HouseSummary[]>('/houses')

    if (data.length === 1) {
      const onlyHouse = data[0]

      if (onlyHouse) {
        return { name: 'house', params: { id: onlyHouse.id } }
      }
    }

    if (data.length === 0) {
      return { name: 'houses' }
    }
  } catch {
    // If the lookup fails, the dashboard can show its own loading error.
  }

  return { name: 'dashboard' }
}
