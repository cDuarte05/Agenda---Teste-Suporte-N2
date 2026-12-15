<script setup lang="ts">
import Message from 'primevue/message'

defineProps<{
  severity?: 'error' | 'info'
}>()
</script>

<template>
  <Message :severity="severity ?? 'info'">
    <slot />
  </Message>
</template>
