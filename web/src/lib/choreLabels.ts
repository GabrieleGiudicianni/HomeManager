import { useI18n } from 'vue-i18n'
import type { Chore, ChorePriority, ChoreRecurrence } from '@/api/types'
import { intlLocale } from '@/i18n'
import { localIsoDate } from '@/lib/chores'

/**
 * Locale-aware labels for chores. The helpers are reactive: they follow the
 * current locale, so components can call them inside computed values.
 */
export function useChoreLabels() {
  const { t, locale } = useI18n()

  function formatDate(date: Date, options: Intl.DateTimeFormatOptions): string {
    return new Intl.DateTimeFormat(intlLocale(locale.value), options).format(date)
  }

  /** Formats an ISO date as a short label, using today/tomorrow/yesterday when close. */
  function dueDateLabel(dueDate: string): string {
    const today = localIsoDate()

    if (dueDate === today) {
      return t('chores.due.today')
    }

    if (dueDate === localIsoDate(new Date(Date.now() + 86_400_000))) {
      return t('chores.due.tomorrow')
    }

    if (dueDate === localIsoDate(new Date(Date.now() - 86_400_000))) {
      return t('chores.due.yesterday')
    }

    const date = new Date(`${dueDate}T00:00:00`)

    return formatDate(date, {
      day: 'numeric',
      month: 'short',
      ...(date.getFullYear() === new Date().getFullYear() ? {} : { year: 'numeric' }),
    })
  }

  function recurrenceLabel(recurrence: ChoreRecurrence): string | null {
    if (recurrence === 'None') {
      return null
    }

    return t(`chores.recurrence.${recurrence.toLowerCase()}`)
  }

  /** Priority label, or null for the default priority so it does not add noise. */
  function priorityLabel(priority: ChorePriority): string | null {
    if (priority === 'Normal') {
      return null
    }

    return t(`chores.priority.${priority.toLowerCase()}`)
  }

  function completedLabel(chore: Chore): string | null {
    if (!chore.lastCompletedAt) {
      return null
    }

    const date = formatDate(new Date(chore.lastCompletedAt), {
      dateStyle: 'medium',
      timeStyle: 'short',
    })

    return chore.lastCompletedByName
      ? t('chores.completedBy', { date, name: chore.lastCompletedByName })
      : date
  }

  return { dueDateLabel, recurrenceLabel, completedLabel, priorityLabel, formatDate }
}
