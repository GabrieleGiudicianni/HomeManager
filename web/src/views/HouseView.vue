<script setup lang="ts">
import { computed, nextTick, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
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
const route = useRoute()
const router = useRouter()

type HouseTab = 'upcoming' | 'chores' | 'shopping' | 'finance'

const HOUSE_TABS: readonly HouseTab[] = ['upcoming', 'chores', 'shopping', 'finance']

const house = ref<HouseDetails | null>(null)
const loading = ref(true)
const error = ref('')
const tablist = ref<HTMLElement | null>(null)

function isHouseTab(value: unknown): value is HouseTab {
  return typeof value === 'string' && (HOUSE_TABS as readonly string[]).includes(value)
}

const activeTab = ref<HouseTab>(isHouseTab(route.query.tab) ? route.query.tab : 'upcoming')

const tabs = computed<Array<{ key: HouseTab; label: string }>>(() => [
  { key: 'upcoming', label: t('agenda.title') },
  { key: 'chores', label: t('house.tabs.chores') },
  { key: 'shopping', label: t('house.tabs.shopping') },
  { key: 'finance', label: t('house.tabs.finance') },
])

function formatDate(date: Date, options: Intl.DateTimeFormatOptions): string {
  return new Intl.DateTimeFormat(intlLocale(locale.value), options).format(date)
}

const createdLabel = computed(() =>
  house.value ? formatDate(new Date(house.value.createdAt), { dateStyle: 'long' }) : '',
)

/** Keeps the active tab in the URL so refresh, back and shared links work. */
function selectTab(tab: HouseTab): void {
  if (tab === activeTab.value) {
    return
  }

  activeTab.value = tab

  const query = { ...route.query }

  if (tab === 'upcoming') {
    delete query.tab
  } else {
    query.tab = tab
  }

  void router.replace({ query })
}

async function onTabKeydown(event: KeyboardEvent, index: number): Promise<void> {
  if (!['ArrowRight', 'ArrowLeft', 'Home', 'End'].includes(event.key)) {
    return
  }

  event.preventDefault()

  let next = index

  if (event.key === 'ArrowRight') {
    next = (index + 1) % tabs.value.length
  } else if (event.key === 'ArrowLeft') {
    next = (index - 1 + tabs.value.length) % tabs.value.length
  } else if (event.key === 'Home') {
    next = 0
  } else {
    next = tabs.value.length - 1
  }

  const nextTab = tabs.value[next]

  if (!nextTab) {
    return
  }

  selectTab(nextTab.key)
  await nextTick()
  tablist.value?.querySelectorAll<HTMLButtonElement>('[role="tab"]')[next]?.focus()
}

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

watch(
  () => route.query.tab,
  (value) => {
    const tab = isHouseTab(value) ? value : 'upcoming'

    if (tab !== activeTab.value) {
      activeTab.value = tab
    }
  },
)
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

      <div ref="tablist" class="section-tabs" role="tablist" :aria-label="t('house.sections')">
        <button
          v-for="(tab, index) in tabs"
          :id="`house-tab-${tab.key}`"
          :key="tab.key"
          type="button"
          role="tab"
          class="section-tab"
          :class="{ 'section-tab--active': activeTab === tab.key }"
          :aria-selected="activeTab === tab.key"
          aria-controls="house-tabpanel"
          :tabindex="activeTab === tab.key ? 0 : -1"
          @click="selectTab(tab.key)"
          @keydown="onTabKeydown($event, index)"
        >
          {{ tab.label }}
        </button>
      </div>

      <div id="house-tabpanel" role="tabpanel" :aria-labelledby="`house-tab-${activeTab}`">
        <UpcomingChores v-if="activeTab === 'upcoming'" :house-id="house.id" />

        <ChoreSection v-else-if="activeTab === 'chores'" :house-id="house.id" />

        <ShoppingList v-else-if="activeTab === 'shopping'" :house-id="house.id" />

        <FinanceSection v-else :house-id="house.id" />
      </div>
    </template>
  </section>
</template>
