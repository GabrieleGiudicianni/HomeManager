<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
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
        <button type="button" class="btn btn--ghost" @click="handleLogout">
          {{ t('app.logout') }}
        </button>
      </div>
    </header>

    <main class="app-main">
      <RouterView />
    </main>
  </div>
</template>
