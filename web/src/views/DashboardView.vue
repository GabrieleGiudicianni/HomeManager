<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { api } from '@/api/client'
import { apiErrorMessage } from '@/api/errors'
import type { HouseSummary } from '@/api/types'
import { useAuthStore } from '@/stores/auth'
import UpcomingChores from '@/components/UpcomingChores.vue'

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

async function loadHouses(): Promise<void> {
  loading.value = true
  error.value = ''

  try {
    const { data } = await api.get<HouseSummary[]>('/houses')
    houses.value = data
  } catch (e) {
    error.value = apiErrorMessage(e, 'Impossibile caricare le case.')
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
    createError.value = apiErrorMessage(e, 'Impossibile creare la casa.')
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
    joinError.value = apiErrorMessage(e, 'Impossibile unirsi alla casa.')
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
        <h1>Ciao{{ auth.user ? `, ${auth.user.displayName}` : '' }} 👋</h1>
        <p class="muted">Ecco cosa c'è da fare e le tue case.</p>
      </div>
    </div>

    <UpcomingChores />

    <h2 class="section-title">Le tue case</h2>

    <p v-if="error" class="alert alert--error">{{ error }}</p>

    <p v-if="loading" class="muted">Caricamento…</p>

    <div v-else-if="houses.length > 0" class="houses-grid">
      <RouterLink
        v-for="house in houses"
        :key="house.id"
        :to="{ name: 'house', params: { id: house.id } }"
        class="card house-card"
      >
        <h2>{{ house.name }}</h2>
        <span class="badge" :class="{ 'badge--member': house.role === 'Member' }">
          {{ house.role === 'Owner' ? 'Proprietario' : 'Membro' }}
        </span>
      </RouterLink>
    </div>

    <div v-else class="card empty-state">
      <p>Non fai ancora parte di nessuna casa.</p>
      <p class="muted">Creane una qui sotto oppure unisciti con un codice invito.</p>
    </div>

    <div class="grid-2">
      <section class="card">
        <h2>Crea una casa</h2>
        <form class="form" @submit.prevent="createHouse">
          <label class="field">
            <span>Nome della casa</span>
            <input v-model="newHouseName" type="text" maxlength="100" placeholder="Es. Casa" required />
          </label>

          <p v-if="createError" class="alert alert--error">{{ createError }}</p>

          <button class="btn btn--primary" type="submit" :disabled="creating">
            {{ creating ? 'Creazione…' : 'Crea casa' }}
          </button>
        </form>
      </section>

      <section class="card">
        <h2>Unisciti a una casa</h2>
        <form class="form" @submit.prevent="joinHouse">
          <label class="field">
            <span>Codice invito</span>
            <input
              v-model="joinCode"
              type="text"
              maxlength="16"
              placeholder="Es. ABCD2345"
              autocomplete="off"
              required
            />
          </label>

          <p v-if="joinError" class="alert alert--error">{{ joinError }}</p>

          <button class="btn btn--primary" type="submit" :disabled="joining">
            {{ joining ? 'Accesso…' : 'Unisciti' }}
          </button>
        </form>
      </section>
    </div>
  </section>
</template>
