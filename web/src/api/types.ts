export interface User {
  id: string
  displayName: string
  email: string
}

export type HouseRole = 'Owner' | 'Member'

export interface HouseSummary {
  id: string
  name: string
  role: HouseRole
}

export interface HouseMember {
  userId: string
  displayName: string
  role: HouseRole
  joinedAt: string
}

export interface HouseDetails {
  id: string
  name: string
  ownerId: string
  createdAt: string
  members: HouseMember[]
}

export interface Invitation {
  code: string
  expiresAt: string
}

export type ChoreRecurrence = 'None' | 'Daily' | 'Weekly' | 'Monthly'

export type ChorePriority = 'Low' | 'Normal' | 'High'

export type ChoreStatus = 'Todo' | 'InProgress'

export interface Chore {
  id: string
  title: string
  notes: string | null
  dueDate: string | null
  recurrence: ChoreRecurrence
  priority: ChorePriority
  status: ChoreStatus
  lastCompletedAt: string | null
  lastCompletedByUserId: string | null
  lastCompletedByName: string | null
  createdAt: string
}

export interface AgendaItem {
  houseId: string
  houseName: string
  chore: Chore
}

export interface ShoppingItem {
  id: string
  name: string
  quantity: string | null
  isPurchased: boolean
  createdAt: string
}

export type FinanceEntryType = 'Expense' | 'Income'

export interface FinanceEntry {
  id: string
  type: FinanceEntryType
  amount: number
  description: string
  category: string
  date: string
  createdAt: string
  createdByName: string
}
