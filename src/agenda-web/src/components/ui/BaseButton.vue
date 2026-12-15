<script setup lang="ts">
import { computed } from 'vue'
import Button from 'primevue/button'

const props = defineProps<{
  type?: 'button' | 'submit' | 'reset'
  variant?: 'primary' | 'secondary' | 'ghost' | 'danger'
  size?: 'sm' | 'md'
  loading?: boolean
  disabled?: boolean
}>()

const severity = computed(() => {
  if (props.variant === 'secondary') return 'secondary'
  if (props.variant === 'danger') return 'danger'
  return undefined
})
</script>

<template>
  <Button
    :type="type ?? 'button'"
    :severity="severity"
    :text="variant === 'ghost'"
    :size="size === 'sm' ? 'small' : undefined"
    :loading="loading"
    :disabled="disabled || loading"
  >
    <slot />
  </Button>
</template>
