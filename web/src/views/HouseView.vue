<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { api } from '@/api/client'
import { apiErrorMessage } from '@/api/errors'
import type { HouseDetails, Invitation } from '@/api/types'
import { useAuthStore } from '@/stores/auth'
import ChoreSection from '@/components/ChoreSection.vue'

const props = defineProps<{ id: string }>()

const auth = useAuthStore()

const house = ref<HouseDetails | null>(null)
const loading = ref(true)
const error = ref('')

const invitation = ref<Invitation | null>(null)
const creatingInvitation = ref(false)
const invitationError = ref('')
const copied = ref(false)

const isOwner = computed(
  () => house.value !== null && auth.user !== null && house.value.ownerId === auth.user.id,
)

const expiresLabel = computed(() =>
  invitation.value
    ? new Intl.DateTimeFormat('it-IT', { dateStyle: 'long', timeStyle: 'short' }).format(
        new Date(invitation.value.expiresAt),
      )
    : '',
)

function joinedLabel(isoDate: string): string {
  return new Intl.DateTimeFormat('it-IT', { dateStyle: 'medium' }).format(new Date(isoDate))
}

async function load(): Promise<void> {
  loading.value = true
  error.value = ''

  try {
    const { data } = await api.get<HouseDetails>(`/houses/${props.id}`)
    house.value = data
  } catch (e) {
    error.value = apiErrorMessage(e, 'Impossibile caricare la casa.')
  } finally {
    loading.value = false
  }
}

async function createInvitation(): Promise<void> {
  creatingInvitation.value = true
  invitationError.value = ''
  copied.value = false

  try {
    const { data } = await api.post<Invitation>(`/houses/${props.id}/invitations`, {
      expiresInDays: 7,
    })
    invitation.value = data
  } catch (e) {
    invitationError.value = apiErrorMessage(e, 'Impossibile creare l\'invito.')
  } finally {
    creatingInvitation.value = false
  }
}

async function copyCode(): Promise<void> {
  if (!invitation.value) {
    return
  }

  try {
    await navigator.clipboard.writeText(invitation.value.code)
    copied.value = true
    window.setTimeout(() => {
      copied.value = false
    }, 2000)
  } catch {
    copied.value = false
  }
}

onMounted(load)
watch(() => props.id, load)
</script>

<template>
  <section>
    <p class="breadcrumb">
      <RouterLink :to="{ name: 'dashboard' }">← Le tue case</RouterLink>
    </p>

    <p v-if="error" class="alert alert--error">{{ error }}</p>

    <p v-else-if="loading" class="muted">Caricamento…</p>

    <template v-else-if="house">
      <div class="page-head">
        <div>
          <h1>{{ house.name }}</h1>
          <p class="muted">
            Creata il
            {{ new Intl.DateTimeFormat('it-IT', { dateStyle: 'long' }).format(new Date(house.createdAt)) }}
          </p>
        </div>
      </div>

      <ChoreSection :house-id="house.id" :members="house.members" />

      <section class="card">
        <h2>Membri</h2>
        <ul class="member-list">
          <li v-for="member in house.members" :key="member.userId" class="member">
            <div>
              <strong>{{ member.displayName }}</strong>
              <span class="hint"> · dal {{ joinedLabel(member.joinedAt) }}</span>
            </div>
            <span class="badge" :class="{ 'badge--member': member.role === 'Member' }">
              {{ member.role === 'Owner' ? 'Proprietario' : 'Membro' }}
            </span>
          </li>
        </ul>
      </section>

      <section v-if="isOwner" class="card invite-card">
        <h2>Invita qualcuno</h2>

        <template v-if="invitation">
          <p class="muted">Condividi questo codice. Può essere usato una sola volta.</p>
          <div class="invite-code">
            <span class="code">{{ invitation.code }}</span>
            <button type="button" class="btn btn--ghost" @click="copyCode">
              {{ copied ? 'Copiato!' : 'Copia' }}
            </button>
          </div>
          <p class="hint">Scade il {{ expiresLabel }}.</p>
          <button
            type="button"
            class="btn btn--ghost"
            :disabled="creatingInvitation"
            @click="createInvitation"
          >
            Genera un altro codice
          </button>
        </template>

        <template v-else>
          <p class="muted">
            Genera un codice valido 7 giorni per far entrare un'altra persona in questa casa.
          </p>
          <button
            type="button"
            class="btn btn--primary"
            :disabled="creatingInvitation"
            @click="createInvitation"
          >
            {{ creatingInvitation ? 'Generazione…' : 'Genera codice invito' }}
          </button>
        </template>

        <p v-if="invitationError" class="alert alert--error">{{ invitationError }}</p>
      </section>
    </template>
  </section>
</template>
