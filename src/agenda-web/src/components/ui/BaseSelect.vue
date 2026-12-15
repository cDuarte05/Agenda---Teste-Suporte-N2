<script setup lang="ts">
import Select from 'primevue/select'

export interface SelectOption {
  value: string
  label: string
}

defineProps<{
  id: string
  label: string
  modelValue: string
  options: SelectOption[]
  disabled?: boolean
}>()

const emitir = defineEmits<{ 'update:modelValue': [string] }>()
</script>

<template>
  <div class="campo">
    <label :for="id">{{ label }}</label>
    <Select
      :input-id="id"
      :aria-label="label"
      :model-value="modelValue"
      :options="options"
      option-label="label"
      option-value="value"
      fluid
      :disabled="disabled"
      @update:model-value="valor => emitir('update:modelValue', String(valor ?? ''))"
    />
  </div>
</template>
