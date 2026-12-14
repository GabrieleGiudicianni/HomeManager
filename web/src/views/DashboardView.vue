<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import { api } from '@/api/client'
import { apiErrorMessage } from '@/api/errors'
import type { HouseSummary } from '@/api/types'
import LanguageSwitch from '@/components/LanguageSwitch.vue'
import UpcomingChores from '@/components/UpcomingChores.vue'
import { useRoleLabel } from '@/lib/roles'
import { useAuthStore } from '@/stores/auth'

const { t } = useI18n()
const roleLabel = useRoleLabel()
const router = useRouter()
const auth = useAuthStore()

const houses = ref<HouseSummary[]>([])
const loading = ref(true)
const error = ref('')

const newHouseName = ref('')
const creating = ref(false)
const createError = ref('')

const joinCode = ref('')
const joining = ref(false)
const joinError = ref('')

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

async function createHouse(): Promise<void> {
  creating.value = true
  createError.value = ''

  try {
    const { data } = await api.post<HouseSummary>('/houses', {
      name: newHouseName.value.trim(),
    })
    houses.value.push(data)
    newHouseName.value = ''
    await router.push({ name: 'house', params: { id: data.id } })
  } catch (e) {
    createError.value = apiErrorMessage(e, t('dashboard.create.error'))
  } finally {
    creating.value = false
  }
}

async function joinHouse(): Promise<void> {
  joining.value = true
  joinError.value = ''

  try {
    const { data } = await api.post<HouseSummary>('/houses/join', {
      code: joinCode.value.trim(),
    })

    if (!houses.value.some((house) => house.id === data.id)) {
      houses.value.push(data)
    }

    joinCode.value = ''
    await router.push({ name: 'house', params: { id: data.id } })
  } catch (e) {
    joinError.value = apiErrorMessage(e, t('dashboard.join.error'))
  } finally {
    joining.value = false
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

    <h2 class="section-title">{{ t('dashboard.houses') }}</h2>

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
      <p>{{ t('dashboard.empty.title') }}</p>
      <p class="muted">{{ t('dashboard.empty.hint') }}</p>
    </div>

    <div class="grid-2">
      <section class="card">
        <h2>{{ t('dashboard.create.title') }}</h2>
        <form class="form" @submit.prevent="createHouse">
          <label class="field">
            <span>{{ t('dashboard.create.name') }}</span>
            <input
              v-model="newHouseName"
              type="text"
              maxlength="100"
              :placeholder="t('dashboard.create.placeholder')"
              required
            />
          </label>

          <p v-if="createError" class="alert alert--error">{{ createError }}</p>

          <button class="btn btn--primary" type="submit" :disabled="creating">
            {{ creating ? t('dashboard.create.submitting') : t('dashboard.create.submit') }}
          </button>
        </form>
      </section>

      <section class="card">
        <h2>{{ t('dashboard.join.title') }}</h2>
        <form class="form" @submit.prevent="joinHouse">
          <label class="field">
            <span>{{ t('dashboard.join.code') }}</span>
            <input
              v-model="joinCode"
              type="text"
              maxlength="16"
              :placeholder="t('dashboard.join.placeholder')"
              autocomplete="off"
              required
            />
          </label>

          <p v-if="joinError" class="alert alert--error">{{ joinError }}</p>

          <button class="btn btn--primary" type="submit" :disabled="joining">
            {{ joining ? t('dashboard.join.submitting') : t('dashboard.join.submit') }}
          </button>
        </form>
      </section>
    </div>
  </section>
</template>
