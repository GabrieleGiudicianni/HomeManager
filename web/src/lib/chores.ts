import type { Chore } from '@/api/types'

export type ChoreTone = 'success' | 'warning' | 'danger' | 'info'

export interface ChoreStatus {
  /** Translation key for the status label. */
  labelKey: string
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
    return { labelKey: 'chores.status.done', tone: 'success' }
  }

  if (!chore.dueDate) {
    return null
  }

  const today = localIsoDate()

  if (chore.dueDate < today) {
    return { labelKey: 'chores.status.late', tone: 'danger' }
  }

  if (chore.dueDate === today) {
    return { labelKey: 'chores.status.today', tone: 'warning' }
  }

  return null
}

/**
 * Workflow badge for a chore someone has started. Completed chores show no
 * workflow badge: their "done" state comes from the completion history.
 */
export function choreWorkflowStatus(chore: Chore): ChoreStatus | null {
  if (chore.status === 'InProgress' && !isChoreDone(chore)) {
    return { labelKey: 'chores.status.inProgress', tone: 'info' }
  }

  return null
}
