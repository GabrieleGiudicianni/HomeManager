import { computed, ref } from 'vue'

/**
 * Number of requests that have been slow for longer than the threshold.
 * The startup banner stays visible until every slow request has settled.
 */
const slowRequestCount = ref(0)

export const isSlowRequest = computed(() => slowRequestCount.value > 0)

export function markRequestSlow(): void {
  slowRequestCount.value += 1
}

export function markRequestFast(): void {
  slowRequestCount.value = Math.max(0, slowRequestCount.value - 1)
}
