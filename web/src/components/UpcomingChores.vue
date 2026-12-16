<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '@/api/client'
import { apiErrorMessage } from '@/api/errors'
import type { AgendaItem } from '@/api/types'
import { useChoreLabels } from '@/lib/choreLabels'
import { choreStatus, choreWorkflowStatus, isChoreDone, localIsoDate } from '@/lib/chores'

const days = 7

type FilterKey = 'all' | 'inProgress'

const { t } = useI18n()
const { dueDateLabel, recurrenceLabel, priorityLabel } = useChoreLabels()

const items = ref<AgendaItem[]>([])
const loading = ref(true)
const error = ref('')
const pending = ref<Record<string, boolean>>({})
const filter = ref<FilterKey>('all')

const activeRows = computed(() =>
  items.value
    .filter((item) => !isChoreDone(item.chore))
    .map((item) => ({
      id: item.chore.id,
      houseId: item.houseId,
      houseName: item.houseName,
      title: item.chore.title,
      dueDate: item.chore.dueDate,
      dueLabel: item.chore.dueDate ? dueDateLabel(item.chore.dueDate) : null,
      recurrence: recurrenceLabel(item.chore.recurrence),
      priority: priorityLabel(item.chore.priority),
      workflow: choreWorkflowStatus(item.chore),
      status: choreStatus(item.chore),
      inProgress: item.chore.status === 'InProgress',
    })),
)

const inProgressCount = computed(() => activeRows.value.filter((row) => row.inProgress).length)

const chips = computed<Array<{ key: FilterKey; label: string; count: number }>>(() => [
  { key: 'all', label: t('agenda.filters.all'), count: activeRows.value.length },
  { key: 'inProgress', label: t('agenda.filters.inProgress'), count: inProgressCount.value },
])

const visibleRows = computed(() =>
  filter.value === 'inProgress'
    ? activeRows.value.filter((row) => row.inProgress)
    : activeRows.value,
)

const groups = computed(() => {
  const today = localIsoDate()
  const rows = visibleRows.value

  return [
    {
      key: 'late',
      title: t('agenda.groups.late'),
      rows: rows.filter((row) => (row.dueDate ?? '') < today),
    },
    {
      key: 'today',
      title: t('agenda.groups.today'),
      rows: rows.filter((row) => row.dueDate === today),
    },
    {
      key: 'soon',
      title: t('agenda.groups.soon', { days }),
      rows: rows.filter((row) => (row.dueDate ?? '') > today),
    },
  ].filter((group) => group.rows.length > 0)
})

const total = computed(() => visibleRows.value.length)

async function load(silent = false): Promise<void> {
  if (!silent) {
    loading.value = true
  }

  error.value = ''

  try {
    const { data } = await api.get<AgendaItem[]>(`/agenda/chores?days=${days}`)
    items.value = data
  } catch (e) {
    error.value = apiErrorMessage(e, t('agenda.loadError'))
  } finally {
    loading.value = false
  }
}

async function complete(row: { id: string; houseId: string }): Promise<void> {
  pending.value[row.id] = true
  error.value = ''

  try {
    await api.post(`/houses/${row.houseId}/chores/${row.id}/complete`)
    await load(true)
  } catch (e) {
    error.value = apiErrorMessage(e, t('agenda.completeError'))
  } finally {
    pending.value[row.id] = false
  }
}

onMounted(() => load())
</script>

<template>
  <section class="card">
    <div class="card-head">
      <h2>{{ t('agenda.title') }}</h2>
      <span v-if="total > 0" class="badge">{{ total }}</span>
    </div>

    <div
      v-if="inProgressCount > 0"
      class="tabs"
      role="group"
      :aria-label="t('agenda.filter')"
    >
      <button
        v-for="chip in chips"
        :key="chip.key"
        type="button"
        class="tab"
        :class="{ 'tab--active': filter === chip.key }"
        @click="filter = chip.key"
      >
        {{ chip.label }}
        <span class="tab-count">{{ chip.count }}</span>
      </button>
    </div>

    <p v-if="error" class="alert alert--error">{{ error }}</p>

    <p v-else-if="loading" class="muted">{{ t('common.loading') }}</p>

    <p v-else-if="total === 0" class="muted">
      <template v-if="filter !== 'all'">
        {{ t('agenda.empty.filtered') }}
      </template>
      <template v-else>{{ t('agenda.empty.all', { days }) }}</template>
    </p>

    <template v-else>
      <div v-for="group in groups" :key="group.key" class="agenda-group">
        <h3>{{ group.title }}</h3>

        <ul class="chore-list">
          <li v-for="row in group.rows" :key="row.id" class="chore">
            <button
              type="button"
              class="chore-check"
              :disabled="pending[row.id]"
              :aria-label="t('chores.markDone', { title: row.title })"
              @click="complete(row)"
            >
              ✓
            </button>

            <div class="chore-body">
              <div class="chore-title-row">
                <strong>{{ row.title }}</strong>
                <span v-if="row.workflow" class="badge" :class="`badge--${row.workflow.tone}`">
                  {{ t(row.workflow.labelKey) }}
                </span>
                <span v-if="row.status" class="badge" :class="`badge--${row.status.tone}`">
                  {{ t(row.status.labelKey) }}
                </span>
                <RouterLink class="hint" :to="{ name: 'house', params: { id: row.houseId } }">
                  {{ row.houseName }}
                </RouterLink>
              </div>

              <p class="chore-meta">
                <template v-if="row.priority">{{ row.priority }}</template>
                <template v-if="row.priority && (row.dueLabel || row.recurrence)"> · </template>
                <template v-if="row.dueLabel">{{ row.dueLabel }}</template>
                <template v-if="row.dueLabel && row.recurrence"> · </template>
                <template v-if="row.recurrence">{{ row.recurrence }}</template>
              </p>
            </div>
          </li>
        </ul>
      </div>
    </template>
  </section>
</template>
