<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '@/api/client'
import { apiErrorMessage } from '@/api/errors'
import type { HouseDetails, Invitation } from '@/api/types'
import ChoreSection from '@/components/ChoreSection.vue'
import ShoppingList from '@/components/ShoppingList.vue'
import { intlLocale } from '@/i18n'
import { useRoleLabel } from '@/lib/roles'
import { useAuthStore } from '@/stores/auth'

const props = defineProps<{ id: string }>()

const { t, locale } = useI18n()
const roleLabel = useRoleLabel()
const auth = useAuthStore()

type HouseTab = 'chores' | 'shopping' | 'house'

const house = ref<HouseDetails | null>(null)
const loading = ref(true)
const error = ref('')
const activeTab = ref<HouseTab>('chores')

const invitation = ref<Invitation | null>(null)
const creatingInvitation = ref(false)
const invitationError = ref('')
const copied = ref(false)

const isOwner = computed(
  () => house.value !== null && auth.user !== null && house.value.ownerId === auth.user.id,
)

function formatDate(date: Date, options: Intl.DateTimeFormatOptions): string {
  return new Intl.DateTimeFormat(intlLocale(locale.value), options).format(date)
}

const createdLabel = computed(() =>
  house.value ? formatDate(new Date(house.value.createdAt), { dateStyle: 'long' }) : '',
)

const expiresLabel = computed(() =>
  invitation.value
    ? formatDate(new Date(invitation.value.expiresAt), { dateStyle: 'long', timeStyle: 'short' })
    : '',
)

function joinedLabel(isoDate: string): string {
  return formatDate(new Date(isoDate), { dateStyle: 'medium' })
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
    invitationError.value = apiErrorMessage(e, t('house.invite.error'))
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
      <RouterLink :to="{ name: 'dashboard' }">← {{ t('house.back') }}</RouterLink>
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
          :class="{ 'section-tab--active': activeTab === 'house' }"
          :aria-selected="activeTab === 'house'"
          @click="activeTab = 'house'"
        >
          {{ t('house.tabs.house') }}
        </button>
      </div>

      <ChoreSection v-if="activeTab === 'chores'" :house-id="house.id" />

      <ShoppingList v-else-if="activeTab === 'shopping'" :house-id="house.id" />

      <template v-else>
        <section class="card">
          <h2>{{ t('house.members') }}</h2>
          <ul class="member-list">
            <li v-for="member in house.members" :key="member.userId" class="member">
              <div>
                <strong>{{ member.displayName }}</strong>
                <span class="hint">
                  · {{ t('house.memberSince', { date: joinedLabel(member.joinedAt) }) }}
                </span>
              </div>
              <span class="badge" :class="{ 'badge--member': member.role === 'Member' }">
                {{ roleLabel(member.role) }}
              </span>
            </li>
          </ul>
        </section>

        <section v-if="isOwner" class="card invite-card">
          <h2>{{ t('house.invite.title') }}</h2>

          <template v-if="invitation">
            <p class="muted">{{ t('house.invite.share') }}</p>
            <div class="invite-code">
              <span class="code">{{ invitation.code }}</span>
              <button type="button" class="btn btn--ghost" @click="copyCode">
                {{ copied ? t('house.invite.copied') : t('house.invite.copy') }}
              </button>
            </div>
            <p class="hint">{{ t('house.invite.expires', { date: expiresLabel }) }}</p>
            <button
              type="button"
              class="btn btn--ghost"
              :disabled="creatingInvitation"
              @click="createInvitation"
            >
              {{ t('house.invite.generateAnother') }}
            </button>
          </template>

          <template v-else>
            <p class="muted">{{ t('house.invite.description') }}</p>
            <button
              type="button"
              class="btn btn--primary"
              :disabled="creatingInvitation"
              @click="createInvitation"
            >
              {{ creatingInvitation ? t('house.invite.generating') : t('house.invite.generate') }}
            </button>
          </template>

          <p v-if="invitationError" class="alert alert--error">{{ invitationError }}</p>
        </section>
      </template>
    </template>
  </section>
</template>
