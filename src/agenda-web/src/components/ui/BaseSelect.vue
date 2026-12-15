<script setup lang="ts">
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
    <select
      :id="id"
      :value="modelValue"
      :disabled="disabled"
      @change="emitir('update:modelValue', ($event.target as HTMLSelectElement).value)"
    >
      <option v-for="opcao in options" :key="opcao.value" :value="opcao.value">
        {{ opcao.label }}
      </option>
    </select>
  </div>
</template>
