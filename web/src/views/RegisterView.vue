<script setup lang="ts">
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { apiErrorMessage } from '@/api/errors'
import { useAuthStore } from '@/stores/auth'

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
    error.value = apiErrorMessage(e, 'Impossibile creare l\'account. Controlla i dati inseriti.')
  } finally {
    loading.value = false
  }
}
</script>

<template>
  <section class="auth-card">
    <h1>Crea un account</h1>
    <p class="muted">Inizia a organizzare la tua casa in pochi secondi.</p>

    <form class="form" @submit.prevent="submit">
      <label class="field">
        <span>Nome</span>
        <input v-model="displayName" type="text" maxlength="50" autocomplete="name" required />
      </label>

      <label class="field">
        <span>Email</span>
        <input v-model="email" type="email" autocomplete="email" required />
      </label>

      <label class="field">
        <span>Password</span>
        <input
          v-model="password"
          type="password"
          minlength="8"
          autocomplete="new-password"
          required
        />
        <span class="hint">Almeno 8 caratteri, con maiuscola, minuscola e un numero.</span>
      </label>

      <p v-if="error" class="alert alert--error">{{ error }}</p>

      <button class="btn btn--primary" type="submit" :disabled="loading">
        {{ loading ? 'Creazione…' : 'Registrati' }}
      </button>
    </form>

    <p class="auth-switch">
      Hai già un account?
      <RouterLink to="/login">Accedi</RouterLink>
    </p>
  </section>
</template>
