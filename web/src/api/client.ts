import axios, { type InternalAxiosRequestConfig } from 'axios'
import { markRequestFast, markRequestSlow } from '@/lib/requestStatus'

/**
 * Shared HTTP client. In development, the Vite proxy forwards /api to the .NET API.
 * In production, frontend and API will be served from the same origin.
 */
export const api = axios.create({
  baseURL: '/api',
  withCredentials: true,
})

const SLOW_REQUEST_THRESHOLD_MS = 2500

const slowTimers = new WeakMap<
  InternalAxiosRequestConfig,
  { timer: ReturnType<typeof setTimeout>; isSlow: boolean }
>()

api.interceptors.request.use((config) => {
  const entry = {
    isSlow: false,
    timer: setTimeout(() => {
      entry.isSlow = true
      markRequestSlow()
    }, SLOW_REQUEST_THRESHOLD_MS),
  }

  slowTimers.set(config, entry)

  return config
})

function finishRequest(config?: InternalAxiosRequestConfig): void {
  if (!config) {
    return
  }

  const entry = slowTimers.get(config)

  if (!entry) {
    return
  }

  clearTimeout(entry.timer)
  slowTimers.delete(config)

  if (entry.isSlow) {
    markRequestFast()
  }
}

api.interceptors.response.use(
  (response) => {
    finishRequest(response.config)
    return response
  },
  (error) => {
    finishRequest(error.config)
    return Promise.reject(error)
  },
)
