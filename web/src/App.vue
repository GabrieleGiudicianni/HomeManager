<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import { isSlowRequest } from '@/lib/requestStatus'
import { useAuthStore } from '@/stores/auth'

const { t } = useI18n()
const auth = useAuthStore()
const router = useRouter()

async function handleLogout(): Promise<void> {
  await auth.logout()
  await router.push({ name: 'login' })
}
</script>

<template>
  <div class="app-shell">
    <header class="app-header">
      <RouterLink to="/" class="brand">🏠 HomeManager</RouterLink>

      <div v-if="auth.user" class="app-header__user">
        <span class="app-header__name">{{ auth.user.displayName }}</span>
        <RouterLink :to="{ name: 'houses' }" class="btn btn--ghost btn--small">
          {{ t('app.houses') }}
        </RouterLink>
        <button type="button" class="btn btn--ghost btn--small" @click="handleLogout">
          {{ t('app.logout') }}
        </button>
      </div>
    </header>

    <main class="app-main">
      <div
        v-if="isSlowRequest && auth.initialized"
        class="startup-notice"
        role="status"
        aria-live="polite"
      >
        <span class="startup-notice__spinner" aria-hidden="true"></span>
        <div>
          <strong>{{ t('app.slowRequest.title') }}</strong>
          <span class="startup-notice__hint">{{ t('app.slowRequest.hint') }}</span>
        </div>
      </div>

      <div v-if="!auth.initialized" class="boot-screen" role="status" aria-live="polite">
        <span class="startup-notice__spinner" aria-hidden="true"></span>
        <div>
          <strong>{{ t('app.starting.title') }}</strong>
          <span v-if="isSlowRequest" class="startup-notice__hint">
            {{ t('app.starting.hint') }}
          </span>
        </div>
      </div>

      <RouterView v-else />
    </main>
  </div>
</template>
