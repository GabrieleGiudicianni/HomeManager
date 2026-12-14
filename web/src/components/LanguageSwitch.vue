<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import { SUPPORTED_LOCALES, setLocale } from '@/i18n'

const { t, locale } = useI18n()
</script>

<template>
  <div class="lang-switch" role="group" :aria-label="t('language.switch')">
    <button
      v-for="code in SUPPORTED_LOCALES"
      :key="code"
      type="button"
      class="lang-switch__btn"
      :class="{ 'lang-switch__btn--active': locale === code }"
      :title="t(`language.${code}`)"
      :aria-pressed="locale === code"
      @click="setLocale(code)"
    >
      {{ code.toUpperCase() }}
    </button>
  </div>
</template>
