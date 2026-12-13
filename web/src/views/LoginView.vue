<script setup lang="ts">
import { ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { apiErrorMessage } from '@/api/errors'
import { useAuthStore } from '@/stores/auth'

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
    error.value = apiErrorMessage(e, 'Email o password non corretti.')
  } finally {
    loading.value = false
  }
}
</script>

<template>
  <section class="auth-card">
    <h1>Accedi</h1>
    <p class="muted">Bentornato! Inserisci le tue credenziali.</p>

    <form class="form" @submit.prevent="submit">
      <label class="field">
        <span>Email</span>
        <input v-model="email" type="email" autocomplete="email" required />
      </label>

      <label class="field">
        <span>Password</span>
        <input v-model="password" type="password" autocomplete="current-password" required />
      </label>

      <p v-if="error" class="alert alert--error">{{ error }}</p>

      <button class="btn btn--primary" type="submit" :disabled="loading">
        {{ loading ? 'Accesso…' : 'Accedi' }}
      </button>
    </form>

    <p class="auth-switch">
      Non hai un account?
      <RouterLink to="/register">Registrati</RouterLink>
    </p>
  </section>
</template>
