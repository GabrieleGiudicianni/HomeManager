<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '@/api/client'
import { apiErrorMessage } from '@/api/errors'
import type { HouseDetails } from '@/api/types'
import ChoreSection from '@/components/ChoreSection.vue'
import FinanceSection from '@/components/FinanceSection.vue'
import ShoppingList from '@/components/ShoppingList.vue'
import UpcomingChores from '@/components/UpcomingChores.vue'
import { intlLocale } from '@/i18n'

const props = defineProps<{ id: string }>()

const { t, locale } = useI18n()

type HouseTab = 'upcoming' | 'chores' | 'shopping' | 'finance'

const house = ref<HouseDetails | null>(null)
const loading = ref(true)
const error = ref('')
const activeTab = ref<HouseTab>('upcoming')

function formatDate(date: Date, options: Intl.DateTimeFormatOptions): string {
  return new Intl.DateTimeFormat(intlLocale(locale.value), options).format(date)
}

const createdLabel = computed(() =>
  house.value ? formatDate(new Date(house.value.createdAt), { dateStyle: 'long' }) : '',
)

async function load(): Promise<void> {
  loading.value = true
  error.value = ''

  try {
    const { data } = await api.get<HouseDetails>(`/houses/${props.id}`)
    house.value = data
  } catch (e) {
    error.value = apiErrorMessage(e, t('house.loadError'))
  } finally {
    loading.value = false
  }
}

onMounted(load)
watch(() => props.id, load)
</script>

<template>
  <section>
    <p class="breadcrumb">
      <RouterLink :to="{ name: 'houses' }">← {{ t('house.back') }}</RouterLink>
    </p>

    <p v-if="error" class="alert alert--error">{{ error }}</p>

    <p v-else-if="loading" class="muted">{{ t('common.loading') }}</p>

    <template v-else-if="house">
      <div class="page-head">
        <div>
          <h1>{{ house.name }}</h1>
          <p class="muted">{{ t('house.createdOn', { date: createdLabel }) }}</p>
        </div>
      </div>

      <div class="section-tabs" role="tablist" :aria-label="t('house.sections')">
        <button
          type="button"
          role="tab"
          class="section-tab"
          :class="{ 'section-tab--active': activeTab === 'upcoming' }"
          :aria-selected="activeTab === 'upcoming'"
          @click="activeTab = 'upcoming'"
        >
          {{ t('agenda.title') }}
        </button>
        <button
          type="button"
          role="tab"
          class="section-tab"
          :class="{ 'section-tab--active': activeTab === 'chores' }"
          :aria-selected="activeTab === 'chores'"
          @click="activeTab = 'chores'"
        >
          {{ t('house.tabs.chores') }}
        </button>
        <button
          type="button"
          role="tab"
          class="section-tab"
          :class="{ 'section-tab--active': activeTab === 'shopping' }"
          :aria-selected="activeTab === 'shopping'"
          @click="activeTab = 'shopping'"
        >
          {{ t('house.tabs.shopping') }}
        </button>
        <button
          type="button"
          role="tab"
          class="section-tab"
          :class="{ 'section-tab--active': activeTab === 'finance' }"
          :aria-selected="activeTab === 'finance'"
          @click="activeTab = 'finance'"
        >
          {{ t('house.tabs.finance') }}
        </button>
      </div>

      <UpcomingChores v-if="activeTab === 'upcoming'" :house-id="house.id" />

      <ChoreSection v-else-if="activeTab === 'chores'" :house-id="house.id" />

      <ShoppingList v-else-if="activeTab === 'shopping'" :house-id="house.id" />

      <FinanceSection v-else :house-id="house.id" />
    </template>
  </section>
</template>
