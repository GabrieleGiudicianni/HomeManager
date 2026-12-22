<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '@/api/client'
import { apiErrorMessage } from '@/api/errors'
import type { Chore, ChorePriority, ChoreRecurrence } from '@/api/types'
import { useChoreLabels } from '@/lib/choreLabels'
import { choreStatus, choreWorkflowStatus, isChoreDone } from '@/lib/chores'

const props = defineProps<{ houseId: string }>()

const { t } = useI18n()
const { dueDateLabel, recurrenceLabel, completedLabel, priorityLabel } = useChoreLabels()

type FormMode = 'closed' | 'create' | 'edit'
type FilterKey = 'all' | 'todo' | 'inProgress' | 'done'
type SortKey = 'due' | 'priority'

const priorityRank: Record<ChorePriority, number> = { Low: 0, Normal: 1, High: 2 }

const chores = ref<Chore[]>([])
const loading = ref(true)
const error = ref('')
const filter = ref<FilterKey>('all')
const sortBy = ref<SortKey>('due')
const search = ref('')

const mode = ref<FormMode>('closed')
const editingId = ref<string | null>(null)
const saving = ref(false)
const formError = ref('')
const form = ref({
  title: '',
  notes: '',
  dueDate: '',
  recurrence: 'None' as ChoreRecurrence,
  priority: 'Normal' as ChorePriority,
})

const pending = ref<Record<string, boolean>>({})

const hasChores = computed(() => chores.value.length > 0)

const filterCounts = computed<Record<FilterKey, number>>(() => {
  const counts: Record<FilterKey, number> = {
    all: chores.value.length,
    todo: 0,
    inProgress: 0,
    done: 0,
  }

  for (const chore of chores.value) {
    if (isChoreDone(chore)) {
      counts.done += 1
    } else if (chore.status === 'InProgress') {
      counts.inProgress += 1
    } else {
      counts.todo += 1
    }
  }

  return counts
})

const filterChips = computed<Array<{ key: FilterKey; labelKey: string; count: number }>>(() =>
  (['all', 'todo', 'inProgress', 'done'] as FilterKey[]).map((key) => ({
    key,
    labelKey: `chores.filters.${key}`,
    count: filterCounts.value[key],
  })),
)

function matchesFilter(chore: Chore): boolean {
  switch (filter.value) {
    case 'todo':
      return !isChoreDone(chore) && chore.status === 'Todo'
    case 'inProgress':
      return !isChoreDone(chore) && chore.status === 'InProgress'
    case 'done':
      return isChoreDone(chore)
    default:
      return true
  }
}

function compareDueDate(a: Chore, b: Chore): number {
  const dueA = a.dueDate ?? '9999-12-31'
  const dueB = b.dueDate ?? '9999-12-31'

  return dueA.localeCompare(dueB)
}

/** Due date first; on the same day the most urgent chore comes first. */
function compareByDue(a: Chore, b: Chore): number {
  return (
    compareDueDate(a, b) ||
    priorityRank[b.priority] - priorityRank[a.priority] ||
    a.createdAt.localeCompare(b.createdAt)
  )
}

/** Highest priority first; between equals the closest due date wins. */
function compareByPriority(a: Chore, b: Chore): number {
  return (
    priorityRank[b.priority] - priorityRank[a.priority] ||
    compareDueDate(a, b) ||
    a.createdAt.localeCompare(b.createdAt)
  )
}

const visibleChores = computed(() => {
  const query = search.value.trim().toLowerCase()

  return chores.value
    .filter(matchesFilter)
    .filter((chore) => !query || chore.title.toLowerCase().includes(query))
    .sort(sortBy.value === 'priority' ? compareByPriority : compareByDue)
})

const rows = computed(() =>
  visibleChores.value.map((chore) => ({
    chore,
    done: isChoreDone(chore),
    workflow: choreWorkflowStatus(chore),
    status: choreStatus(chore),
    dueLabel: chore.dueDate ? dueDateLabel(chore.dueDate) : null,
    recurrenceLabel: recurrenceLabel(chore.recurrence),
    priorityLabel: priorityLabel(chore.priority),
    completedLabel: completedLabel(chore),
  })),
)

async function load(): Promise<void> {
  loading.value = true
  error.value = ''

  try {
    const { data } = await api.get<Chore[]>(`/houses/${props.houseId}/chores`)
    chores.value = data
  } catch (e) {
    error.value = apiErrorMessage(e, t('chores.loadError'))
  } finally {
    loading.value = false
  }
}

function resetForm(): void {
  form.value = {
    title: '',
    notes: '',
    dueDate: '',
    recurrence: 'None',
    priority: 'Normal',
  }
}

function closeForm(): void {
  mode.value = 'closed'
  editingId.value = null
  formError.value = ''
  resetForm()
}

function openCreate(): void {
  closeForm()
  mode.value = 'create'
}

function closeMenus(): void {
  document.querySelectorAll<HTMLDetailsElement>('.chore-menu[open]').forEach((menu) => {
    menu.open = false
  })
}

/** Keeps only one "⋯" menu open at a time. */
function closeOtherMenus(event: Event): void {
  const current = event.target as HTMLDetailsElement

  if (!current.open) {
    return
  }

  document.querySelectorAll<HTMLDetailsElement>('.chore-menu[open]').forEach((menu) => {
    if (menu !== current) {
      menu.open = false
    }
  })
}

function openEdit(chore: Chore): void {
  closeMenus()
  mode.value = 'edit'
  editingId.value = chore.id
  formError.value = ''
  form.value = {
    title: chore.title,
    notes: chore.notes ?? '',
    dueDate: chore.dueDate ?? '',
    recurrence: chore.recurrence,
    priority: chore.priority,
  }
}

async function save(): Promise<void> {
  saving.value = true
  formError.value = ''

  const payload = {
    title: form.value.title.trim(),
    notes: form.value.notes.trim() || null,
    dueDate: form.value.dueDate || null,
    recurrence: form.value.recurrence,
    priority: form.value.priority,
  }

  try {
    if (mode.value === 'edit' && editingId.value) {
      const { data } = await api.put<Chore>(
        `/houses/${props.houseId}/chores/${editingId.value}`,
        payload,
      )

      const index = chores.value.findIndex((item) => item.id === data.id)

      if (index >= 0) {
        chores.value[index] = data
      }
    } else {
      const { data } = await api.post<Chore>(`/houses/${props.houseId}/chores`, payload)
      chores.value.push(data)
    }

    closeForm()
  } catch (e) {
    formError.value = apiErrorMessage(
      e,
      mode.value === 'edit' ? t('chores.updateError') : t('chores.createError'),
    )
  } finally {
    saving.value = false
  }
}

async function toggleStatus(chore: Chore): Promise<void> {
  pending.value[chore.id] = true
  error.value = ''

  try {
    const { data } = await api.post<Chore>(`/houses/${props.houseId}/chores/${chore.id}/status`, {
      status: chore.status === 'InProgress' ? 'Todo' : 'InProgress',
    })

    const index = chores.value.findIndex((item) => item.id === chore.id)

    if (index >= 0) {
      chores.value[index] = data
    }
  } catch (e) {
    error.value = apiErrorMessage(e, t('chores.statusError'))
  } finally {
    pending.value[chore.id] = false
  }
}

async function completeChore(chore: Chore): Promise<void> {
  pending.value[chore.id] = true
  error.value = ''

  try {
    const { data } = await api.post<Chore>(`/houses/${props.houseId}/chores/${chore.id}/complete`)
    const index = chores.value.findIndex((item) => item.id === chore.id)

    if (index >= 0) {
      chores.value[index] = data
    }
  } catch (e) {
    error.value = apiErrorMessage(e, t('chores.completeError'))
  } finally {
    pending.value[chore.id] = false
  }
}

async function deleteChore(chore: Chore): Promise<void> {
  closeMenus()

  if (!window.confirm(t('chores.confirmDelete', { title: chore.title }))) {
    return
  }

  pending.value[chore.id] = true
  error.value = ''

  try {
    await api.delete(`/houses/${props.houseId}/chores/${chore.id}`)
    chores.value = chores.value.filter((item) => item.id !== chore.id)

    if (editingId.value === chore.id) {
      closeForm()
    }
  } catch (e) {
    error.value = apiErrorMessage(e, t('chores.deleteError'))
  } finally {
    pending.value[chore.id] = false
  }
}

onMounted(load)
watch(() => props.houseId, load)
</script>

<template>
  <section class="card">
    <div class="card-head">
      <h2>{{ t('chores.title') }}</h2>
      <button
        type="button"
        class="btn btn--ghost btn--small"
        @click="mode === 'closed' ? openCreate() : closeForm()"
      >
        {{ mode === 'closed' ? t('chores.add') : t('chores.cancel') }}
      </button>
    </div>

    <form v-if="mode !== 'closed'" class="form" @submit.prevent="save">
      <label class="field">
        <span>{{ t('chores.form.title') }}</span>
        <input
          v-model="form.title"
          type="text"
          maxlength="100"
          :placeholder="t('chores.form.titlePlaceholder')"
          required
        />
      </label>

      <label class="field">
        <span>{{ t('chores.form.notes') }}</span>
        <textarea
          v-model="form.notes"
          rows="2"
          maxlength="500"
          :placeholder="t('chores.form.notesPlaceholder')"
        />
      </label>

      <div class="form-row">
        <label class="field">
          <span>{{ t('chores.form.due') }}</span>
          <input v-model="form.dueDate" type="date" />
        </label>

        <label class="field">
          <span>{{ t('chores.form.priority') }}</span>
          <select v-model="form.priority">
            <option value="Low">{{ t('chores.priorityOptions.low') }}</option>
            <option value="Normal">{{ t('chores.priorityOptions.normal') }}</option>
            <option value="High">{{ t('chores.priorityOptions.high') }}</option>
          </select>
        </label>

        <label class="field">
          <span>{{ t('chores.form.recurrence') }}</span>
          <select v-model="form.recurrence">
            <option value="None">{{ t('chores.recurrenceOptions.none') }}</option>
            <option value="Daily">{{ t('chores.recurrenceOptions.daily') }}</option>
            <option value="Weekly">{{ t('chores.recurrenceOptions.weekly') }}</option>
            <option value="Monthly">{{ t('chores.recurrenceOptions.monthly') }}</option>
          </select>
        </label>
      </div>

      <p v-if="formError" class="alert alert--error">{{ formError }}</p>

      <button class="btn btn--primary" type="submit" :disabled="saving">
        {{
          saving
            ? t('chores.form.saving')
            : mode === 'edit'
              ? t('chores.form.save')
              : t('chores.form.submit')
        }}
      </button>
    </form>

    <p v-if="error" class="alert alert--error">{{ error }}</p>

    <p v-if="loading" class="muted">{{ t('common.loading') }}</p>

    <p v-else-if="!hasChores" class="muted">{{ t('chores.empty') }}</p>

    <template v-else>
      <div class="chore-toolbar">
        <div class="tabs" role="group" :aria-label="t('chores.filter')">
          <button
            v-for="chip in filterChips"
            :key="chip.key"
            type="button"
            class="tab"
            :class="{ 'tab--active': filter === chip.key }"
            @click="filter = chip.key"
          >
            {{ t(chip.labelKey) }}
            <span class="tab-count">{{ chip.count }}</span>
          </button>
        </div>

        <div class="chore-toolbar__controls">
          <input
            v-model="search"
            type="search"
            class="chore-search"
            :placeholder="t('chores.searchPlaceholder')"
            :aria-label="t('chores.search')"
          />

          <select v-model="sortBy" class="chore-sort" :aria-label="t('chores.sort.label')">
            <option value="due">{{ t('chores.sort.due') }}</option>
            <option value="priority">{{ t('chores.sort.priority') }}</option>
          </select>
        </div>
      </div>

      <p v-if="rows.length === 0" class="muted">{{ t('chores.emptyFiltered') }}</p>

      <ul v-else class="chore-list">
        <li
          v-for="row in rows"
          :key="row.chore.id"
          class="chore"
          :class="{
            'chore--done': row.done,
            'chore--high': row.chore.priority === 'High' && !row.done,
          }"
        >
          <button
            type="button"
            class="chore-check"
            :disabled="pending[row.chore.id]"
            :aria-label="t('chores.markDone', { title: row.chore.title })"
            @click="completeChore(row.chore)"
          >
            ✓
          </button>

          <div class="chore-body">
            <div class="chore-title-row">
              <strong>{{ row.chore.title }}</strong>
              <span v-if="row.workflow" class="badge" :class="`badge--${row.workflow.tone}`">
                {{ t(row.workflow.labelKey) }}
              </span>
              <span v-if="row.status" class="badge" :class="`badge--${row.status.tone}`">
                {{ t(row.status.labelKey) }}
              </span>
            </div>

            <p class="chore-meta">
              <template v-if="row.priorityLabel">{{ row.priorityLabel }}</template>
              <template v-if="row.priorityLabel && (row.dueLabel || row.recurrenceLabel)">
                ·
              </template>
              <template v-if="row.dueLabel">{{ row.dueLabel }}</template>
              <template v-if="row.dueLabel && row.recurrenceLabel"> · </template>
              <template v-if="row.recurrenceLabel">{{ row.recurrenceLabel }}</template>
            </p>

            <p v-if="row.chore.notes" class="chore-notes">{{ row.chore.notes }}</p>

            <p v-if="row.completedLabel" class="hint">
              {{ t('chores.lastTime', { date: row.completedLabel }) }}
            </p>
          </div>

          <div class="chore-actions">
            <button
              v-if="!row.done"
              type="button"
              class="btn btn--ghost btn--small"
              :disabled="pending[row.chore.id]"
              @click="toggleStatus(row.chore)"
            >
              {{
                row.chore.status === 'InProgress'
                  ? t('chores.stopProgress')
                  : t('chores.startProgress')
              }}
            </button>

            <details class="chore-menu" @toggle="closeOtherMenus">
              <summary
                class="btn btn--ghost btn--small chore-menu__toggle"
                :aria-label="t('chores.moreActions', { title: row.chore.title })"
              >
                <span aria-hidden="true">⋯</span>
              </summary>

              <div class="chore-menu__panel">
                <button
                  type="button"
                  class="btn btn--ghost btn--small"
                  :disabled="pending[row.chore.id]"
                  @click="openEdit(row.chore)"
                >
                  {{ t('chores.edit') }}
                </button>

                <button
                  type="button"
                  class="btn btn--ghost btn--small chore-delete"
                  :disabled="pending[row.chore.id]"
                  @click="deleteChore(row.chore)"
                >
                  {{ t('chores.delete') }}
                </button>
              </div>
            </details>
          </div>
        </li>
      </ul>
    </template>
  </section>
</template>
