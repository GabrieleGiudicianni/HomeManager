<script setup lang="ts">
import { computed, nextTick, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '@/api/client'
import { apiErrorMessage } from '@/api/errors'
import type { FinanceEntry, FinanceEntryType } from '@/api/types'
import { intlLocale } from '@/i18n'
import { localIsoDate } from '@/lib/chores'
import { formatAmountInput, parseAmountInput } from '@/lib/money'

const props = defineProps<{ houseId: string }>()

const { t, locale } = useI18n()

type SortKey = 'date-desc' | 'date-asc' | 'amount-desc' | 'amount-asc'

const DEFAULT_CATEGORIES = [
  'groceries',
  'home',
  'bills',
  'transport',
  'health',
  'leisure',
  'shopping',
  'salary',
  'other',
] as const

const NEW_CATEGORY_VALUE = '__new__'

const entries = ref<FinanceEntry[]>([])
const loading = ref(true)
const error = ref('')
const pending = ref<Record<string, boolean>>({})

const amountInput = ref<HTMLInputElement | null>(null)
const newCategoryInput = ref<HTMLInputElement | null>(null)
const form = ref({
  type: 'Expense' as FinanceEntryType,
  amount: '',
  description: '',
  category: '',
  newCategory: '',
  date: localIsoDate(),
})
const formOpen = ref(false)
const editingId = ref<string | null>(null)
const adding = ref(false)
const formError = ref('')
const amountError = ref('')
const sortBy = ref<SortKey>('date-desc')
const selectedCategory = ref('')

const selectedYear = ref(localIsoDate().slice(0, 4))
const selectedMonth = ref(localIsoDate().slice(5, 7))

function monthName(month: string): string {
  const label = new Intl.DateTimeFormat(intlLocale(locale.value), { month: 'long' }).format(
    new Date(2020, Number(month) - 1, 1),
  )

  return label.charAt(0).toUpperCase() + label.slice(1)
}

const currencyFormatter = computed(
  () =>
    new Intl.NumberFormat(intlLocale(locale.value), {
      style: 'currency',
      currency: 'EUR',
      // Italian only groups numbers from 5 digits by default: keep 1.234,50 € consistent.
      useGrouping: 'always',
    }),
)

function formatCurrency(value: number): string {
  return currencyFormatter.value.format(value)
}

function formatDate(date: string): string {
  return new Intl.DateTimeFormat(intlLocale(locale.value), {
    day: '2-digit',
    month: 'short',
  }).format(new Date(`${date}T00:00:00`))
}

function typeLabel(type: FinanceEntryType): string {
  return type === 'Income' ? t('finance.types.income') : t('finance.types.expense')
}

function formatSignedAmount(entry: FinanceEntry): string {
  const amount = formatCurrency(entry.amount)

  return entry.type === 'Income' ? `+${amount}` : `−${amount}`
}

function categoryLabel(category: string): string {
  if ((DEFAULT_CATEGORIES as readonly string[]).includes(category)) {
    return t(`finance.categories.${category}`)
  }

  return category
}

const isNewCategory = computed(() => form.value.category === NEW_CATEGORY_VALUE)

const customCategories = computed(() => {
  const defaults = new Set<string>(DEFAULT_CATEGORIES)
  const values = new Set<string>()

  for (const entry of entries.value) {
    if (entry.category && !defaults.has(entry.category)) {
      values.add(entry.category)
    }
  }

  return [...values].sort((a, b) => a.localeCompare(b, intlLocale(locale.value)))
})

const formCategoryOptions = computed(() => [
  ...DEFAULT_CATEGORIES.map((key) => ({ value: key, label: categoryLabel(key) })),
  ...customCategories.value.map((category) => ({ value: category, label: category })),
])

const resolvedCategory = computed(() => {
  if (!isNewCategory.value) {
    return form.value.category
  }

  const name = form.value.newCategory.trim()

  if (!name) {
    return ''
  }

  const existing = formCategoryOptions.value.find(
    (option) =>
      option.value.toLowerCase() === name.toLowerCase() ||
      option.label.toLowerCase() === name.toLowerCase(),
  )

  return existing ? existing.value : name
})

const categoryFilterOptions = computed(() => {
  const values = new Set(
    entries.value.map((entry) => entry.category).filter((category) => category.length > 0),
  )

  return [...values]
    .map((value) => ({ value, label: categoryLabel(value) }))
    .sort((a, b) => a.label.localeCompare(b.label, intlLocale(locale.value)))
})

const parsedAmount = computed(() => parseAmountInput(form.value.amount))
const isEditing = computed(() => editingId.value !== null)

const monthOptions = computed(() =>
  Array.from({ length: 12 }, (_, index) => {
    const value = (index + 1).toString().padStart(2, '0')

    return { value, label: monthName(value) }
  }),
)

const yearOptions = computed(() => {
  const years = new Set(entries.value.map((entry) => entry.date.slice(0, 4)))
  years.add(localIsoDate().slice(0, 4))
  years.add(selectedYear.value)

  return [...years].sort().reverse()
})

const selectedPeriodLabel = computed(
  () => `${monthName(selectedMonth.value)} ${selectedYear.value}`,
)

const filteredEntries = computed(() =>
  selectedCategory.value
    ? entries.value.filter((entry) => entry.category === selectedCategory.value)
    : entries.value,
)

const monthEntries = computed(() =>
  filteredEntries.value.filter(
    (entry) =>
      entry.date.slice(0, 4) === selectedYear.value &&
      entry.date.slice(5, 7) === selectedMonth.value,
  ),
)

function computeTotals(list: FinanceEntry[]): { income: number; expenses: number } {
  let income = 0
  let expenses = 0

  for (const entry of list) {
    const cents = Math.round(entry.amount * 100)

    if (entry.type === 'Income') {
      income += cents
    } else {
      expenses += cents
    }
  }

  return { income: income / 100, expenses: expenses / 100 }
}

const totals = computed(() => computeTotals(monthEntries.value))

const balance = computed(() => totals.value.income - totals.value.expenses)

const yearEntries = computed(() =>
  filteredEntries.value.filter((entry) => entry.date.slice(0, 4) === selectedYear.value),
)

const yearTotals = computed(() => computeTotals(yearEntries.value))

const yearBalance = computed(() => yearTotals.value.income - yearTotals.value.expenses)

const visibleEntries = computed(() =>
  [...monthEntries.value].sort((a, b) => {
    switch (sortBy.value) {
      case 'date-asc':
        return a.date.localeCompare(b.date) || a.createdAt.localeCompare(b.createdAt)
      case 'amount-desc':
        return b.amount - a.amount || b.date.localeCompare(a.date)
      case 'amount-asc':
        return a.amount - b.amount || b.date.localeCompare(a.date)
      default:
        return b.date.localeCompare(a.date) || b.createdAt.localeCompare(a.createdAt)
    }
  }),
)

async function load(): Promise<void> {
  loading.value = true
  error.value = ''

  try {
    const { data } = await api.get<FinanceEntry[]>(`/houses/${props.houseId}/finance-entries`)
    entries.value = data
  } catch (e) {
    error.value = apiErrorMessage(e, t('finance.loadError'))
  } finally {
    loading.value = false
  }
}

function resetForm(): void {
  editingId.value = null
  form.value.type = 'Expense'
  form.value.amount = ''
  form.value.description = ''
  form.value.category = ''
  form.value.newCategory = ''
  form.value.date = localIsoDate()
  formError.value = ''
  amountError.value = ''
}

function toggleForm(): void {
  if (formOpen.value) {
    formOpen.value = false
    resetForm()
    return
  }

  resetForm()
  formOpen.value = true
  void nextTick(() => amountInput.value?.focus())
}

function startEdit(entry: FinanceEntry): void {
  editingId.value = entry.id
  form.value.type = entry.type
  form.value.amount = formatAmountInput(entry.amount, intlLocale(locale.value))
  form.value.description = entry.description
  form.value.category = entry.category
  form.value.newCategory = ''
  form.value.date = entry.date
  formError.value = ''
  amountError.value = ''
  formOpen.value = true
  void nextTick(() => amountInput.value?.focus())
}

async function saveEntry(): Promise<void> {
  formError.value = ''
  amountError.value = ''

  const amount = parsedAmount.value

  if (amount === null) {
    amountError.value = t('finance.amountInvalid')
    amountInput.value?.focus()
    return
  }

  if (!form.value.description.trim() || !resolvedCategory.value || !form.value.date) {
    formError.value = t('finance.invalidForm')
    return
  }

  const payload = {
    type: form.value.type,
    amount: Math.round(amount * 100) / 100,
    description: form.value.description.trim(),
    category: resolvedCategory.value,
    date: form.value.date,
  }

  adding.value = true

  try {
    if (editingId.value) {
      const { data } = await api.put<FinanceEntry>(
        `/houses/${props.houseId}/finance-entries/${editingId.value}`,
        payload,
      )
      const index = entries.value.findIndex((item) => item.id === data.id)

      if (index >= 0) {
        entries.value[index] = data
      } else {
        entries.value.push(data)
      }

      selectedYear.value = data.date.slice(0, 4)
      selectedMonth.value = data.date.slice(5, 7)
      formOpen.value = false
      resetForm()
    } else {
      const { data } = await api.post<FinanceEntry>(
        `/houses/${props.houseId}/finance-entries`,
        payload,
      )

      entries.value.push(data)
      selectedYear.value = data.date.slice(0, 4)
      selectedMonth.value = data.date.slice(5, 7)
      form.value.amount = ''
      form.value.description = ''
      form.value.newCategory = ''
      form.value.category = data.category
      await nextTick()
      amountInput.value?.focus()
    }
  } catch (e) {
    formError.value = apiErrorMessage(
      e,
      t(editingId.value ? 'finance.updateError' : 'finance.createError'),
    )
  } finally {
    adding.value = false
  }
}

async function deleteEntry(entry: FinanceEntry): Promise<void> {
  if (!window.confirm(t('finance.confirmDelete', { description: entry.description }))) {
    return
  }

  pending.value[entry.id] = true
  error.value = ''

  try {
    await api.delete(`/houses/${props.houseId}/finance-entries/${entry.id}`)
    entries.value = entries.value.filter((item) => item.id !== entry.id)

    if (editingId.value === entry.id) {
      formOpen.value = false
      resetForm()
    }
  } catch (e) {
    error.value = apiErrorMessage(e, t('finance.deleteError'))
  } finally {
    pending.value[entry.id] = false
  }
}

onMounted(load)

watch(isNewCategory, async (value) => {
  if (value) {
    await nextTick()
    newCategoryInput.value?.focus()
  }
})

watch(
  () => form.value.amount,
  () => {
    amountError.value = ''
  },
)

watch(categoryFilterOptions, (options) => {
  if (
    selectedCategory.value &&
    !options.some((option) => option.value === selectedCategory.value)
  ) {
    selectedCategory.value = ''
  }
})

watch(
  () => props.houseId,
  () => {
    selectedYear.value = localIsoDate().slice(0, 4)
    selectedMonth.value = localIsoDate().slice(5, 7)
    selectedCategory.value = ''
    formOpen.value = false
    resetForm()
    load()
  },
)
</script>

<template>
  <section class="card finance-card">
    <div class="card-head">
      <h2>{{ t('finance.title') }}</h2>
      <button type="button" class="btn btn--ghost btn--small" @click="toggleForm">
        {{ formOpen ? t('finance.cancel') : t('finance.add') }}
      </button>
    </div>

    <p class="muted finance-subtitle">{{ t('finance.subtitle') }}</p>

    <form v-if="formOpen" class="form finance-form" novalidate @submit.prevent="saveEntry">
      <h3 class="finance-form__title">
        {{ isEditing ? t('finance.editTitle') : t('finance.newTitle') }}
      </h3>

      <div class="finance-type" role="group" :aria-label="t('finance.type')">
        <button
          type="button"
          class="finance-type__btn"
          :class="{ 'finance-type__btn--expense': form.type === 'Expense' }"
          :aria-pressed="form.type === 'Expense'"
          @click="form.type = 'Expense'"
        >
          <span aria-hidden="true">−</span>
          {{ t('finance.types.expense') }}
        </button>
        <button
          type="button"
          class="finance-type__btn"
          :class="{ 'finance-type__btn--income': form.type === 'Income' }"
          :aria-pressed="form.type === 'Income'"
          @click="form.type = 'Income'"
        >
          <span aria-hidden="true">+</span>
          {{ t('finance.types.income') }}
        </button>
      </div>

      <label class="field">
        <span>{{ t('finance.amount') }}</span>
        <input
          ref="amountInput"
          v-model="form.amount"
          type="text"
          inputmode="decimal"
          autocomplete="off"
          :placeholder="t('finance.amountPlaceholder')"
          :aria-invalid="amountError ? 'true' : undefined"
          :aria-describedby="amountError ? 'finance-amount-error' : undefined"
          required
        />
        <span
          v-if="amountError"
          id="finance-amount-error"
          class="field-error"
          role="alert"
        >
          {{ amountError }}
        </span>
      </label>

      <label class="field">
        <span>{{ t('finance.description') }}</span>
        <input
          v-model="form.description"
          type="text"
          maxlength="200"
          :placeholder="t('finance.descriptionPlaceholder')"
          required
        />
      </label>

      <label class="field">
        <span>{{ t('finance.category') }}</span>
        <select v-model="form.category" required>
          <option value="" disabled>{{ t('finance.categoryPlaceholder') }}</option>
          <option v-for="option in formCategoryOptions" :key="option.value" :value="option.value">
            {{ option.label }}
          </option>
          <option :value="NEW_CATEGORY_VALUE">{{ t('finance.newCategory') }}</option>
        </select>
      </label>

      <label v-if="isNewCategory" class="field">
        <span>{{ t('finance.newCategoryLabel') }}</span>
        <input
          ref="newCategoryInput"
          v-model="form.newCategory"
          type="text"
          maxlength="50"
          autocomplete="off"
          :placeholder="t('finance.newCategoryPlaceholder')"
          required
        />
      </label>

      <label class="field">
        <span>{{ t('finance.date') }}</span>
        <input v-model="form.date" type="date" required />
      </label>

      <div class="finance-form__actions">
        <button
          type="submit"
          class="btn btn--primary finance-form__submit"
          :disabled="adding"
        >
          {{
            adding
              ? t(isEditing ? 'finance.saving' : 'finance.submitting')
              : t(isEditing ? 'finance.save' : 'finance.submit')
          }}
        </button>
      </div>

      <p v-if="formError" class="alert alert--error" role="alert">{{ formError }}</p>
    </form>

    <p v-if="error" class="alert alert--error finance-message">{{ error }}</p>
    <p v-if="loading" class="muted finance-message">{{ t('common.loading') }}</p>

    <template v-else>
      <section
        class="finance-summary finance-summary--month"
        :aria-label="t('finance.summary.title', { month: selectedPeriodLabel })"
      >
        <div class="finance-summary__head">
          <h3>{{ t('finance.summary.title', { month: selectedPeriodLabel }) }}</h3>
          <span v-if="monthEntries.length > 0" class="badge badge--info">
            {{ t('finance.monthCount', { count: monthEntries.length }) }}
          </span>
        </div>

        <div class="finance-summary__grid">
          <div class="finance-summary__item">
            <span class="finance-summary__label">{{ t('finance.summary.income') }}</span>
            <strong class="finance-summary__value finance-summary__value--income">
              {{ formatCurrency(totals.income) }}
            </strong>
          </div>

          <div class="finance-summary__item">
            <span class="finance-summary__label">{{ t('finance.summary.expenses') }}</span>
            <strong class="finance-summary__value finance-summary__value--expense">
              {{ formatCurrency(totals.expenses) }}
            </strong>
          </div>

          <div class="finance-summary__item finance-summary__item--balance">
            <span class="finance-summary__label">{{ t('finance.summary.balance') }}</span>
            <strong
              class="finance-summary__value"
              :class="{
                'finance-summary__value--income': balance >= 0,
                'finance-summary__value--expense': balance < 0,
              }"
            >
              {{ formatCurrency(balance) }}
            </strong>
          </div>
        </div>
      </section>

      <div class="finance-toolbar">
        <label class="field finance-toolbar__field">
          <span>{{ t('finance.month') }}</span>
          <select v-model="selectedMonth">
            <option v-for="option in monthOptions" :key="option.value" :value="option.value">
              {{ option.label }}
            </option>
          </select>
        </label>

        <label class="field finance-toolbar__field finance-toolbar__field--year">
          <span>{{ t('finance.year') }}</span>
          <select v-model="selectedYear">
            <option v-for="year in yearOptions" :key="year" :value="year">
              {{ year }}
            </option>
          </select>
        </label>

        <label class="field finance-toolbar__field finance-toolbar__field--category">
          <span>{{ t('finance.category') }}</span>
          <select v-model="selectedCategory">
            <option value="">{{ t('finance.allCategories') }}</option>
            <option
              v-for="option in categoryFilterOptions"
              :key="option.value"
              :value="option.value"
            >
              {{ option.label }}
            </option>
          </select>
        </label>

        <label class="field finance-toolbar__field">
          <span>{{ t('finance.sort.label') }}</span>
          <select v-model="sortBy">
            <option value="date-desc">{{ t('finance.sort.dateDesc') }}</option>
            <option value="date-asc">{{ t('finance.sort.dateAsc') }}</option>
            <option value="amount-desc">{{ t('finance.sort.amountDesc') }}</option>
            <option value="amount-asc">{{ t('finance.sort.amountAsc') }}</option>
          </select>
        </label>
      </div>

      <p v-if="entries.length === 0" class="muted finance-message">{{ t('finance.empty') }}</p>
      <p v-else-if="visibleEntries.length === 0" class="muted finance-message">
        {{ selectedCategory ? t('finance.emptyFiltered') : t('finance.emptyMonth') }}
      </p>

      <ul v-else class="finance-list">
        <li
          v-for="entry in visibleEntries"
          :key="entry.id"
          class="finance-entry"
          :class="{ 'finance-entry--income': entry.type === 'Income' }"
        >
          <div class="finance-entry__body">
            <div class="finance-entry__head">
              <strong>{{ entry.description }}</strong>
              <span v-if="entry.createdByName" class="finance-entry__author">
                {{ entry.createdByName }}
              </span>
              <span
                class="badge"
                :class="entry.type === 'Income' ? 'badge--success' : 'badge--danger'"
              >
                {{ typeLabel(entry.type) }}
              </span>
            </div>
            <p class="finance-entry__meta">
              {{ formatDate(entry.date) }} · {{ categoryLabel(entry.category) }}
            </p>
          </div>

          <div class="finance-entry__side">
            <span
              class="finance-entry__amount"
              :class="{
                'finance-entry__amount--income': entry.type === 'Income',
                'finance-entry__amount--expense': entry.type === 'Expense',
              }"
            >
              {{ formatSignedAmount(entry) }}
            </span>
            <div class="finance-entry__actions">
              <button
                type="button"
                class="btn btn--ghost btn--small"
                :disabled="pending[entry.id]"
                @click="startEdit(entry)"
              >
                {{ t('finance.edit') }}
              </button>
              <button
                type="button"
                class="btn btn--ghost btn--small"
                :disabled="pending[entry.id]"
                @click="deleteEntry(entry)"
              >
                {{ t('finance.delete') }}
              </button>
            </div>
          </div>
        </li>
      </ul>

      <section
        class="finance-summary finance-summary--year"
        :aria-label="t('finance.summary.yearTitle', { year: selectedYear })"
      >
        <h3>{{ t('finance.summary.yearTitle', { year: selectedYear }) }}</h3>

        <div class="finance-summary__grid">
          <div class="finance-summary__item">
            <span class="finance-summary__label">{{ t('finance.summary.income') }}</span>
            <strong class="finance-summary__value finance-summary__value--income">
              {{ formatCurrency(yearTotals.income) }}
            </strong>
          </div>

          <div class="finance-summary__item">
            <span class="finance-summary__label">{{ t('finance.summary.expenses') }}</span>
            <strong class="finance-summary__value finance-summary__value--expense">
              {{ formatCurrency(yearTotals.expenses) }}
            </strong>
          </div>

          <div class="finance-summary__item finance-summary__item--balance">
            <span class="finance-summary__label">{{ t('finance.summary.balance') }}</span>
            <strong
              class="finance-summary__value"
              :class="{
                'finance-summary__value--income': yearBalance >= 0,
                'finance-summary__value--expense': yearBalance < 0,
              }"
            >
              {{ formatCurrency(yearBalance) }}
            </strong>
          </div>
        </div>
      </section>
    </template>
  </section>
</template>
