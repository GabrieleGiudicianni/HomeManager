<script setup lang="ts">
import { computed, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '@/api/client'
import { apiErrorMessage } from '@/api/errors'
import type { HouseDetails, HouseRole, Invitation } from '@/api/types'
import { intlLocale } from '@/i18n'
import { useRoleLabel } from '@/lib/roles'
import { useAuthStore } from '@/stores/auth'

const props = defineProps<{ house: HouseDetails; role: HouseRole }>()

const { t, locale } = useI18n()
const roleLabel = useRoleLabel()
const auth = useAuthStore()

const invitation = ref<Invitation | null>(null)
const creatingInvitation = ref(false)
const invitationError = ref('')
const copied = ref(false)

const isOwner = computed(
  () => auth.user !== null && props.house.ownerId === auth.user.id,
)

function formatDate(date: Date, options: Intl.DateTimeFormatOptions): string {
  return new Intl.DateTimeFormat(intlLocale(locale.value), options).format(date)
}

const createdLabel = computed(() =>
  formatDate(new Date(props.house.createdAt), { dateStyle: 'long' }),
)

const expiresLabel = computed(() =>
  invitation.value
    ? formatDate(new Date(invitation.value.expiresAt), { dateStyle: 'long', timeStyle: 'short' })
    : '',
)

function joinedLabel(isoDate: string): string {
  return formatDate(new Date(isoDate), { dateStyle: 'medium' })
}

async function createInvitation(): Promise<void> {
  creatingInvitation.value = true
  invitationError.value = ''
  copied.value = false

  try {
    const { data } = await api.post<Invitation>(`/houses/${props.house.id}/invitations`, {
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
</script>

<template>
  <section class="card">
    <div class="card-head">
      <h2>{{ house.name }}</h2>
      <span class="badge" :class="{ 'badge--member': role === 'Member' }">
        {{ roleLabel(role) }}
      </span>
    </div>

    <div class="house-manage__meta">
      <p class="muted">{{ t('house.createdOn', { date: createdLabel }) }}</p>
      <RouterLink
        :to="{ name: 'house', params: { id: house.id } }"
        class="btn btn--primary btn--small"
      >
        {{ t('houses.open') }}
      </RouterLink>
    </div>

    <h3 class="house-manage__title">{{ t('house.members') }}</h3>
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

    <div v-if="isOwner" class="house-invite">
      <h3 class="house-manage__title">{{ t('house.invite.title') }}</h3>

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

      <p v-if="invitationError" class="alert alert--error house-invite__error">
        {{ invitationError }}
      </p>
    </div>
  </section>
</template>
