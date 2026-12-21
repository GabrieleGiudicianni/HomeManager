<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '@/api/client'
import { apiErrorMessage } from '@/api/errors'
import type { HouseSummary } from '@/api/types'
import LanguageSwitch from '@/components/LanguageSwitch.vue'
import UpcomingChores from '@/components/UpcomingChores.vue'
import { useRoleLabel } from '@/lib/roles'
import { useAuthStore } from '@/stores/auth'

const { t } = useI18n()
const roleLabel = useRoleLabel()
const auth = useAuthStore()

const houses = ref<HouseSummary[]>([])
const loading = ref(true)
const error = ref('')

const greeting = computed(() =>
  auth.user
    ? t('dashboard.greeting', { name: auth.user.displayName })
    : t('dashboard.greetingAnonymous'),
)

async function loadHouses(): Promise<void> {
  loading.value = true
  error.value = ''

  try {
    const { data } = await api.get<HouseSummary[]>('/houses')
    houses.value = data
  } catch (e) {
    error.value = apiErrorMessage(e, t('dashboard.loadError'))
  } finally {
    loading.value = false
  }
}

onMounted(loadHouses)
</script>

<template>
  <section>
    <div class="page-head">
      <div>
        <h1>{{ greeting }}</h1>
        <p class="muted">{{ t('dashboard.subtitle') }}</p>
      </div>

      <LanguageSwitch />
    </div>

    <UpcomingChores />

    <div class="section-head">
      <h2 class="section-title">{{ t('dashboard.houses') }}</h2>
      <RouterLink :to="{ name: 'houses' }" class="btn btn--ghost btn--small">
        {{ t('dashboard.manageHouses') }}
      </RouterLink>
    </div>

    <p v-if="error" class="alert alert--error">{{ error }}</p>

    <p v-if="loading" class="muted">{{ t('common.loading') }}</p>

    <div v-else-if="houses.length > 0" class="houses-grid">
      <RouterLink
        v-for="house in houses"
        :key="house.id"
        :to="{ name: 'house', params: { id: house.id } }"
        class="card house-card"
      >
        <h2>{{ house.name }}</h2>
        <span class="badge" :class="{ 'badge--member': house.role === 'Member' }">
          {{ roleLabel(house.role) }}
        </span>
      </RouterLink>
    </div>

    <div v-else class="card empty-state">
      <p>{{ t('houses.empty.title') }}</p>
      <p class="muted">{{ t('houses.empty.hint') }}</p>
      <RouterLink :to="{ name: 'houses' }" class="btn btn--primary">
        {{ t('dashboard.manageHouses') }}
      </RouterLink>
    </div>
  </section>
</template>
