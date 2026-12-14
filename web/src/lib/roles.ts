import { useI18n } from 'vue-i18n'
import type { HouseRole } from '@/api/types'

/**
 * Locale-aware labels for house roles. Reactive: the returned function follows
 * the current locale, so it can be called inside computed values and templates.
 */
export function useRoleLabel() {
  const { t } = useI18n()

  return function roleLabel(role: HouseRole): string {
    return t(`roles.${role.toLowerCase()}`)
  }
}
