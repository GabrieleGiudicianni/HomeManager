<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import { api } from '@/api/client'
import { apiErrorMessage } from '@/api/errors'
import type { HouseDetails, HouseSummary } from '@/api/types'
import HouseManagementCard from '@/components/HouseManagementCard.vue'
import LanguageSwitch from '@/components/LanguageSwitch.vue'

interface ManagedHouse {
  summary: HouseSummary
  details: HouseDetails
}

const { t } = useI18n()
const router = useRouter()

const houses = ref<ManagedHouse[]>([])
const loading = ref(true)
const error = ref('')

const newHouseName = ref('')
const creating = ref(false)
const createError = ref('')

const joinCode = ref('')
const joining = ref(false)
const joinError = ref('')

async function loadHouses(): Promise<void> {
  loading.value = true
  error.value = ''

  try {
    const { data: summaries } = await api.get<HouseSummary[]>('/houses')
    const managed = await Promise.all(
      summaries.map(async (summary) => {
        const { data } = await api.get<HouseDetails>(`/houses/${summary.id}`)
        return { summary, details: data }
      }),
    )
    houses.value = managed
  } catch (e) {
    error.value = apiErrorMessage(e, t('houses.loadError'))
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
    newHouseName.value = ''
    await router.push({ name: 'house', params: { id: data.id } })
  } catch (e) {
    createError.value = apiErrorMessage(e, t('houses.create.error'))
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
    joinCode.value = ''
    await router.push({ name: 'house', params: { id: data.id } })
  } catch (e) {
    joinError.value = apiErrorMessage(e, t('houses.join.error'))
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
        <h1>{{ t('houses.title') }}</h1>
        <p class="muted">{{ t('houses.subtitle') }}</p>
      </div>

      <LanguageSwitch />
    </div>

    <p v-if="error" class="alert alert--error">{{ error }}</p>

    <p v-else-if="loading" class="muted">{{ t('common.loading') }}</p>

    <template v-else-if="houses.length > 0">
      <HouseManagementCard
        v-for="entry in houses"
        :key="entry.summary.id"
        :house="entry.details"
        :role="entry.summary.role"
      />
    </template>

    <div v-else class="card empty-state">
      <p>{{ t('houses.empty.title') }}</p>
      <p class="muted">{{ t('houses.empty.hint') }}</p>
    </div>

    <div class="grid-2">
      <section class="card">
        <h2>{{ t('houses.create.title') }}</h2>
        <form class="form" @submit.prevent="createHouse">
          <label class="field">
            <span>{{ t('houses.create.name') }}</span>
            <input
              v-model="newHouseName"
              type="text"
              maxlength="100"
              :placeholder="t('houses.create.placeholder')"
              required
            />
          </label>

          <p v-if="createError" class="alert alert--error">{{ createError }}</p>

          <button class="btn btn--primary" type="submit" :disabled="creating">
            {{ creating ? t('houses.create.submitting') : t('houses.create.submit') }}
          </button>
        </form>
      </section>

      <section class="card">
        <h2>{{ t('houses.join.title') }}</h2>
        <form class="form" @submit.prevent="joinHouse">
          <label class="field">
            <span>{{ t('houses.join.code') }}</span>
            <input
              v-model="joinCode"
              type="text"
              maxlength="16"
              :placeholder="t('houses.join.placeholder')"
              autocomplete="off"
              required
            />
          </label>

          <p v-if="joinError" class="alert alert--error">{{ joinError }}</p>

          <button class="btn btn--primary" type="submit" :disabled="joining">
            {{ joining ? t('houses.join.submitting') : t('houses.join.submit') }}
          </button>
        </form>
      </section>
    </div>
  </section>
</template>
