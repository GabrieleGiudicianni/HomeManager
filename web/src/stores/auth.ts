import { computed, ref } from 'vue'
import { defineStore } from 'pinia'
import { api } from '@/api/client'
import type { User } from '@/api/types'

export const useAuthStore = defineStore('auth', () => {
  const user = ref<User | null>(null)
  const initialized = ref(false)

  const isAuthenticated = computed(() => user.value !== null)

  async function fetchMe(): Promise<void> {
    try {
      const { data } = await api.get<User>('/auth/me')
      user.value = data
    } catch {
      user.value = null
    } finally {
      initialized.value = true
    }
  }

  async function login(email: string, password: string): Promise<void> {
    const { data } = await api.post<User>('/auth/login', {
      email,
      password,
      rememberMe: true,
    })
    user.value = data
  }

  async function register(displayName: string, email: string, password: string): Promise<void> {
    const { data } = await api.post<User>('/auth/register', {
      displayName,
      email,
      password,
    })
    user.value = data
  }

  async function logout(): Promise<void> {
    try {
      await api.post('/auth/logout')
    } catch {
      // The session may already be gone (expired cookie, logout from another
      // tab, network error): clearing the local state still logs the user out.
    } finally {
      user.value = null
    }
  }

  return { user, initialized, isAuthenticated, fetchMe, login, register, logout }
})
