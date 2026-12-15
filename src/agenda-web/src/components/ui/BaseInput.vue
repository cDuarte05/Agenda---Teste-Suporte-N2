<script setup lang="ts">
import InputText from 'primevue/inputtext'

defineOptions({ inheritAttrs: false })

defineProps<{
  id: string
  label?: string
  modelValue?: string
  type?: string
  erro?: string
  dica?: string
}>()

const emitir = defineEmits<{ 'update:modelValue': [string] }>()
</script>

<template>
  <div class="campo">
    <label v-if="label" :for="id">{{ label }}</label>
    <InputText
      :id="id"
      v-bind="$attrs"
      :type="type ?? 'text'"
      :model-value="modelValue"
      fluid
      :invalid="!!erro"
      :aria-describedby="erro ? `${id}-erro` : dica ? `${id}-dica` : undefined"
      @update:model-value="valor => emitir('update:modelValue', valor ?? '')"
    />
    <small v-if="dica" :id="`${id}-dica`" class="campo-dica">{{ dica }}</small>
    <small v-if="erro" :id="`${id}-erro`" class="erro" role="alert">{{ erro }}</small>
  </div>
</template>
