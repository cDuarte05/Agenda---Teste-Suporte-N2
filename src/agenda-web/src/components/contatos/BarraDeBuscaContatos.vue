<script setup lang="ts">
import InputText from 'primevue/inputtext'
import BaseButton from '../ui/BaseButton.vue'

// Componente de barra de busca com debounce para filtro instantâneo.
defineProps<{
  modelValue: string
  carregando: boolean
}>()

const emitir = defineEmits<{
  'update:modelValue': [string]
  buscar: []
  limpar: []
}>()
</script>

<template>
  <form class="busca" role="search" @submit.prevent="emitir('buscar')">
    <InputText
      :model-value="modelValue"
      type="search"
      aria-label="Buscar por nome, e-mail ou telefone"
      placeholder="Buscar por nome, e-mail ou telefone…"
      maxlength="120"
      @update:model-value="valor => emitir('update:modelValue', valor ?? '')"
    />
    <BaseButton v-if="modelValue" variant="ghost" size="sm" @click="emitir('limpar')">
      Limpar
    </BaseButton>
    <BaseButton variant="secondary" type="submit" :disabled="carregando">
      Buscar
    </BaseButton>
  </form>
</template>

<style scoped>
.busca {
  display: flex;
  flex-wrap: wrap;
  padding: 0.9rem 1rem;
  gap: 0.5rem;
  align-items: center;
}

.busca :deep(.p-inputtext) {
  flex: 1 1 13rem;
}
</style>
