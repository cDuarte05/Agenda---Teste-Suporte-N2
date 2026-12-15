<script setup lang="ts">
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
    <input
      :id="id"
      v-bind="$attrs"
      :type="type ?? 'text'"
      :value="modelValue"
      :class="{ 'campo-invalido': !!erro }"
      :aria-invalid="!!erro || undefined"
      :aria-describedby="erro ? `${id}-erro` : dica ? `${id}-dica` : undefined"
      @input="emitir('update:modelValue', ($event.target as HTMLInputElement).value)"
    />
    <small v-if="dica" :id="`${id}-dica`" class="campo-dica">{{ dica }}</small>
    <small v-if="erro" :id="`${id}-erro`" class="erro" role="alert">{{ erro }}</small>
  </div>
</template>
