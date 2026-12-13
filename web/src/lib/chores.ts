import type { Chore, ChoreRecurrence } from '@/api/types'

export type ChoreTone = 'success' | 'warning' | 'danger'

export interface ChoreStatus {
  label: string
  tone: ChoreTone
}

function pad(value: number): string {
  return value.toString().padStart(2, '0')
}

/** Returns the local date of a moment as an ISO date (yyyy-MM-dd). */
export function localIsoDate(moment: Date = new Date()): string {
  return `${moment.getFullYear()}-${pad(moment.getMonth() + 1)}-${pad(moment.getDate())}`
}

/**
 * A chore is done when its last completion happened on or after its due date,
 * or at all when it has no due date.
 */
export function isChoreDone(chore: Chore): boolean {
  if (!chore.lastCompletedAt) {
    return false
  }

  if (!chore.dueDate) {
    return true
  }

  return localIsoDate(new Date(chore.lastCompletedAt)) >= chore.dueDate
}

export function choreStatus(chore: Chore): ChoreStatus | null {
  if (isChoreDone(chore)) {
    return { label: 'Fatto', tone: 'success' }
  }

  if (!chore.dueDate) {
    return null
  }

  const today = localIsoDate()

  if (chore.dueDate < today) {
    return { label: 'In ritardo', tone: 'danger' }
  }

  if (chore.dueDate === today) {
    return { label: 'Oggi', tone: 'warning' }
  }

  return null
}

/** Formats an ISO date as a short Italian label, using oggi/domani/ieri when close. */
export function formatDueDate(dueDate: string): string {
  if (dueDate === localIsoDate()) {
    return 'oggi'
  }

  if (dueDate === localIsoDate(new Date(Date.now() + 86_400_000))) {
    return 'domani'
  }

  if (dueDate === localIsoDate(new Date(Date.now() - 86_400_000))) {
    return 'ieri'
  }

  const date = new Date(`${dueDate}T00:00:00`)

  return new Intl.DateTimeFormat('it-IT', {
    day: 'numeric',
    month: 'short',
    ...(date.getFullYear() === new Date().getFullYear() ? {} : { year: 'numeric' }),
  }).format(date)
}

export function recurrenceLabel(recurrence: ChoreRecurrence): string | null {
  switch (recurrence) {
    case 'Daily':
      return 'ogni giorno'
    case 'Weekly':
      return 'ogni settimana'
    case 'Monthly':
      return 'ogni mese'
    default:
      return null
  }
}

export function completedLabel(chore: Chore): string | null {
  if (!chore.lastCompletedAt) {
    return null
  }

  const when = new Intl.DateTimeFormat('it-IT', { dateStyle: 'medium', timeStyle: 'short' }).format(
    new Date(chore.lastCompletedAt),
  )

  return chore.lastCompletedByName ? `${when} da ${chore.lastCompletedByName}` : when
}
