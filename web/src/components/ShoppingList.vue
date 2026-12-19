<script setup lang="ts">
import { computed, nextTick, onMounted, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '@/api/client'
import { apiErrorMessage } from '@/api/errors'
import type { ShoppingItem } from '@/api/types'

const props = defineProps<{ houseId: string }>()

const { t } = useI18n()

const items = ref<ShoppingItem[]>([])
const loading = ref(true)
const error = ref('')

const nameInput = ref<HTMLInputElement | null>(null)
const newName = ref('')
const newQuantity = ref('')
const adding = ref(false)
const formError = ref('')

const pending = ref<Record<string, boolean>>({})
const clearing = ref(false)

const activeItems = computed(() => items.value.filter((item) => !item.isPurchased))
const purchasedItems = computed(() => items.value.filter((item) => item.isPurchased))
const hasItems = computed(() => items.value.length > 0)

async function load(): Promise<void> {
  loading.value = true
  error.value = ''

  try {
    const { data } = await api.get<ShoppingItem[]>(`/houses/${props.houseId}/shopping-items`)
    items.value = data
  } catch (e) {
    error.value = apiErrorMessage(e, t('shopping.loadError'))
  } finally {
    loading.value = false
  }
}

async function addItem(): Promise<void> {
  const name = newName.value.trim()

  if (!name) {
    return
  }

  adding.value = true
  formError.value = ''

  try {
    const { data } = await api.post<ShoppingItem>(`/houses/${props.houseId}/shopping-items`, {
      name,
      quantity: newQuantity.value.trim() || null,
    })

    items.value.push(data)
    newName.value = ''
    newQuantity.value = ''
    await nextTick()
    nameInput.value?.focus()
  } catch (e) {
    formError.value = apiErrorMessage(e, t('shopping.createError'))
  } finally {
    adding.value = false
  }
}

async function toggleItem(item: ShoppingItem): Promise<void> {
  pending.value[item.id] = true
  error.value = ''

  try {
    const { data } = await api.post<ShoppingItem>(
      `/houses/${props.houseId}/shopping-items/${item.id}/toggle`,
    )

    const index = items.value.findIndex((entry) => entry.id === item.id)

    if (index >= 0) {
      items.value[index] = data
    }
  } catch (e) {
    error.value = apiErrorMessage(e, t('shopping.toggleError'))
  } finally {
    pending.value[item.id] = false
  }
}

async function deleteItem(item: ShoppingItem): Promise<void> {
  if (!window.confirm(t('shopping.confirmDelete', { name: item.name }))) {
    return
  }

  pending.value[item.id] = true
  error.value = ''

  try {
    await api.delete(`/houses/${props.houseId}/shopping-items/${item.id}`)
    items.value = items.value.filter((entry) => entry.id !== item.id)
  } catch (e) {
    error.value = apiErrorMessage(e, t('shopping.deleteError'))
  } finally {
    pending.value[item.id] = false
  }
}

async function clearPurchased(): Promise<void> {
  if (!window.confirm(t('shopping.confirmClear'))) {
    return
  }

  clearing.value = true
  error.value = ''

  try {
    await api.delete(`/houses/${props.houseId}/shopping-items/purchased`)
    items.value = items.value.filter((item) => !item.isPurchased)
  } catch (e) {
    error.value = apiErrorMessage(e, t('shopping.clearError'))
  } finally {
    clearing.value = false
  }
}

onMounted(load)
watch(() => props.houseId, load)
</script>

<template>
  <section class="card">
    <div class="card-head">
      <h2>{{ t('shopping.title') }}</h2>
      <span v-if="activeItems.length > 0" class="badge badge--info">
        {{ t('shopping.remaining', { count: activeItems.length }) }}
      </span>
    </div>

    <form class="shopping-add" @submit.prevent="addItem">
      <input
        ref="nameInput"
        v-model="newName"
        class="shopping-add__name"
        type="text"
        maxlength="100"
        :placeholder="t('shopping.addPlaceholder')"
        :aria-label="t('shopping.nameLabel')"
        autocomplete="off"
        required
      />
      <input
        v-model="newQuantity"
        class="shopping-add__quantity"
        type="text"
        maxlength="50"
        :placeholder="t('shopping.quantityPlaceholder')"
        :aria-label="t('shopping.quantityLabel')"
        autocomplete="off"
      />
      <button
        type="submit"
        class="btn btn--primary btn--small shopping-add__button"
        :disabled="adding || !newName.trim()"
      >
        {{ adding ? t('shopping.adding') : t('shopping.add') }}
      </button>
    </form>

    <p v-if="formError" class="alert alert--error shopping-message">{{ formError }}</p>
    <p v-if="error" class="alert alert--error shopping-message">{{ error }}</p>

    <p v-if="loading" class="muted shopping-message">{{ t('common.loading') }}</p>

    <p v-else-if="!hasItems" class="muted shopping-message">{{ t('shopping.empty') }}</p>

    <template v-else>
      <ul v-if="activeItems.length > 0" class="chore-list">
        <li v-for="item in activeItems" :key="item.id" class="chore">
          <button
            type="button"
            class="chore-check"
            :disabled="pending[item.id]"
            :aria-label="t('shopping.markPurchased', { name: item.name })"
            @click="toggleItem(item)"
          >
            ✓
          </button>

          <div class="chore-body shopping-item">
            <strong>{{ item.name }}</strong>
            <span v-if="item.quantity" class="hint">· {{ item.quantity }}</span>
          </div>

          <div class="chore-actions">
            <button
              type="button"
              class="btn btn--ghost btn--small"
              :disabled="pending[item.id]"
              @click="deleteItem(item)"
            >
              {{ t('shopping.delete') }}
            </button>
          </div>
        </li>
      </ul>

      <p v-else class="muted shopping-message">{{ t('shopping.allPurchased') }}</p>

      <div v-if="purchasedItems.length > 0" class="shopping-purchased">
        <div class="shopping-purchased__head">
          <h3>{{ t('shopping.purchased', { count: purchasedItems.length }) }}</h3>
          <button
            type="button"
            class="btn btn--ghost btn--small"
            :disabled="clearing"
            @click="clearPurchased"
          >
            {{ t('shopping.clearPurchased') }}
          </button>
        </div>

        <ul class="chore-list">
          <li v-for="item in purchasedItems" :key="item.id" class="chore chore--done">
            <button
              type="button"
              class="chore-check"
              :disabled="pending[item.id]"
              :aria-label="t('shopping.markNotPurchased', { name: item.name })"
              @click="toggleItem(item)"
            >
              ✓
            </button>

            <div class="chore-body shopping-item">
              <strong>{{ item.name }}</strong>
              <span v-if="item.quantity" class="hint">· {{ item.quantity }}</span>
            </div>

            <div class="chore-actions">
              <button
                type="button"
                class="btn btn--ghost btn--small"
                :disabled="pending[item.id]"
                @click="deleteItem(item)"
              >
                {{ t('shopping.delete') }}
              </button>
            </div>
          </li>
        </ul>
      </div>
    </template>
  </section>
</template>
