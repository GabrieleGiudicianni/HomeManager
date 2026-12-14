<script setup lang="ts">
import { ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRoute, useRouter } from 'vue-router'
import { apiErrorMessage } from '@/api/errors'
import LanguageSwitch from '@/components/LanguageSwitch.vue'
import { useAuthStore } from '@/stores/auth'

const { t } = useI18n()
const auth = useAuthStore()
const router = useRouter()
const route = useRoute()

const email = ref('')
const password = ref('')
const error = ref('')
const loading = ref(false)

async function submit(): Promise<void> {
  error.value = ''
  loading.value = true

  try {
    await auth.login(email.value.trim(), password.value)

    const redirect = typeof route.query.redirect === 'string' ? route.query.redirect : '/'
    await router.push(redirect)
  } catch (e) {
    error.value = apiErrorMessage(e, t('auth.login.error'))
  } finally {
    loading.value = false
  }
}
</script>

<template>
  <section class="auth-card">
    <div class="auth-top">
      <LanguageSwitch />
    </div>

    <h1>{{ t('auth.login.title') }}</h1>
    <p class="muted">{{ t('auth.login.subtitle') }}</p>

    <form class="form" @submit.prevent="submit">
      <label class="field">
        <span>{{ t('auth.email') }}</span>
        <input v-model="email" type="email" autocomplete="email" required />
      </label>

      <label class="field">
        <span>{{ t('auth.password') }}</span>
        <input v-model="password" type="password" autocomplete="current-password" required />
      </label>

      <p v-if="error" class="alert alert--error">{{ error }}</p>

      <button class="btn btn--primary" type="submit" :disabled="loading">
        {{ loading ? t('auth.login.submitting') : t('auth.login.submit') }}
      </button>
    </form>

    <p class="auth-switch">
      {{ t('auth.login.noAccount') }}
      <RouterLink to="/register">{{ t('auth.login.register') }}</RouterLink>
    </p>
  </section>
</template>
