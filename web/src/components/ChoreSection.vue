<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '@/api/client'
import { apiErrorMessage } from '@/api/errors'
import type { Chore, ChoreRecurrence, HouseMember } from '@/api/types'
import { useChoreLabels } from '@/lib/choreLabels'
import { choreStatus, isChoreDone } from '@/lib/chores'

const props = defineProps<{ houseId: string; members: HouseMember[] }>()

const { t } = useI18n()
const { dueDateLabel, recurrenceLabel, completedLabel } = useChoreLabels()

const chores = ref<Chore[]>([])
const loading = ref(true)
const error = ref('')

const showForm = ref(false)
const saving = ref(false)
const formError = ref('')
const form = ref({
  title: '',
  notes: '',
  assignedToUserId: '',
  dueDate: '',
  recurrence: 'None' as ChoreRecurrence,
})

const pending = ref<Record<string, boolean>>({})

const sortChores = computed(() =>
  [...chores.value].sort((a, b) => {
    const dueA = a.dueDate ?? '9999-12-31'
    const dueB = b.dueDate ?? '9999-12-31'
    return dueA === dueB ? a.createdAt.localeCompare(b.createdAt) : dueA.localeCompare(dueB)
  }),
)

const rows = computed(() =>
  sortChores.value.map((chore) => ({
    chore,
    done: isChoreDone(chore),
    status: choreStatus(chore),
    dueLabel: chore.dueDate ? dueDateLabel(chore.dueDate) : null,
    recurrenceLabel: recurrenceLabel(chore.recurrence),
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
    assignedToUserId: '',
    dueDate: '',
    recurrence: 'None',
  }
}

async function createChore(): Promise<void> {
  saving.value = true
  formError.value = ''

  try {
    const { data } = await api.post<Chore>(`/houses/${props.houseId}/chores`, {
      title: form.value.title.trim(),
      notes: form.value.notes.trim() || null,
      assignedToUserId: form.value.assignedToUserId || null,
      dueDate: form.value.dueDate || null,
      recurrence: form.value.recurrence,
    })

    chores.value.push(data)
    resetForm()
    showForm.value = false
  } catch (e) {
    formError.value = apiErrorMessage(e, t('chores.createError'))
  } finally {
    saving.value = false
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
  if (!window.confirm(t('chores.confirmDelete', { title: chore.title }))) {
    return
  }

  pending.value[chore.id] = true
  error.value = ''

  try {
    await api.delete(`/houses/${props.houseId}/chores/${chore.id}`)
    chores.value = chores.value.filter((item) => item.id !== chore.id)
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
      <button type="button" class="btn btn--ghost btn--small" @click="showForm = !showForm">
        {{ showForm ? t('chores.cancel') : t('chores.add') }}
      </button>
    </div>

    <form v-if="showForm" class="form" @submit.prevent="createChore">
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
          <span>{{ t('chores.form.assignee') }}</span>
          <select v-model="form.assignedToUserId">
            <option value="">{{ t('chores.form.nobody') }}</option>
            <option v-for="member in members" :key="member.userId" :value="member.userId">
              {{ member.displayName }}
            </option>
          </select>
        </label>

        <label class="field">
          <span>{{ t('chores.form.due') }}</span>
          <input v-model="form.dueDate" type="date" />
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
        {{ saving ? t('chores.form.saving') : t('chores.form.submit') }}
      </button>
    </form>

    <p v-if="error" class="alert alert--error">{{ error }}</p>

    <p v-if="loading" class="muted">{{ t('common.loading') }}</p>

    <p v-else-if="rows.length === 0" class="muted">{{ t('chores.empty') }}</p>

    <ul v-else class="chore-list">
      <li
        v-for="row in rows"
        :key="row.chore.id"
        class="chore"
        :class="{ 'chore--done': row.done }"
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
            <span v-if="row.status" class="badge" :class="`badge--${row.status.tone}`">
              {{ t(row.status.labelKey) }}
            </span>
          </div>

          <p class="chore-meta">
            <span>{{ row.chore.assignedToName ?? t('chores.unassigned') }}</span>
            <template v-if="row.dueLabel"> · {{ row.dueLabel }}</template>
            <template v-if="row.recurrenceLabel"> · {{ row.recurrenceLabel }}</template>
          </p>

          <p v-if="row.chore.notes" class="chore-notes">{{ row.chore.notes }}</p>

          <p v-if="row.completedLabel" class="hint">
            {{ t('chores.lastTime', { date: row.completedLabel }) }}
          </p>
        </div>

        <button
          type="button"
          class="btn btn--ghost btn--small chore-delete"
          :disabled="pending[row.chore.id]"
          @click="deleteChore(row.chore)"
        >
          {{ t('chores.delete') }}
        </button>
      </li>
    </ul>
  </section>
</template>
