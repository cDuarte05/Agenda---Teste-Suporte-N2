<script setup lang="ts">
defineProps<{
  severity?: 'error' | 'info'
}>()
</script>

<template>
  <div
    :role="severity === 'error' ? 'alert' : 'status'"
    class="alerta"
    :class="severity === 'error' ? 'alerta-erro' : 'alerta-info'"
  >
    <slot />
  </div>
</template>

<style scoped>
.alerta {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.5rem;
  padding: 0.75rem 0.9rem;
  border-radius: var(--radius-sm);
  border: 1px solid transparent;
  font-size: 0.92rem;
  line-height: 1.4;
}

.alerta-erro {
  background-color: var(--danger-soft);
  border-color: var(--danger-border);
  color: var(--danger-text);
}

.alerta-info {
  background-color: var(--info-bg);
  border-color: var(--info-border);
  color: var(--info-text);
}
</style>
