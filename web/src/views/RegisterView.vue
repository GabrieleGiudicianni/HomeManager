<script setup lang="ts">
import { ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import { apiErrorMessage } from '@/api/errors'
import LanguageSwitch from '@/components/LanguageSwitch.vue'
import { useAuthStore } from '@/stores/auth'

const { t } = useI18n()
const auth = useAuthStore()
const router = useRouter()

const displayName = ref('')
const email = ref('')
const password = ref('')
const error = ref('')
const loading = ref(false)

async function submit(): Promise<void> {
  error.value = ''
  loading.value = true

  try {
    await auth.register(displayName.value.trim(), email.value.trim(), password.value)
    await router.push({ name: 'dashboard' })
  } catch (e) {
    error.value = apiErrorMessage(e, t('auth.register.error'))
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

    <h1>{{ t('auth.register.title') }}</h1>
    <p class="muted">{{ t('auth.register.subtitle') }}</p>

    <form class="form" @submit.prevent="submit">
      <label class="field">
        <span>{{ t('auth.register.displayName') }}</span>
        <input v-model="displayName" type="text" maxlength="50" autocomplete="name" required />
      </label>

      <label class="field">
        <span>{{ t('auth.email') }}</span>
        <input v-model="email" type="email" autocomplete="email" required />
      </label>

      <label class="field">
        <span>{{ t('auth.password') }}</span>
        <input
          v-model="password"
          type="password"
          minlength="8"
          autocomplete="new-password"
          required
        />
        <span class="hint">{{ t('auth.register.passwordHint') }}</span>
      </label>

      <p v-if="error" class="alert alert--error">{{ error }}</p>

      <button class="btn btn--primary" type="submit" :disabled="loading">
        {{ loading ? t('auth.register.submitting') : t('auth.register.submit') }}
      </button>
    </form>

    <p class="auth-switch">
      {{ t('auth.register.hasAccount') }}
      <RouterLink to="/login">{{ t('auth.register.login') }}</RouterLink>
    </p>
  </section>
</template>
