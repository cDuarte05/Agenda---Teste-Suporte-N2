<script setup lang="ts">
import { computed } from 'vue'

const props = defineProps<{
  nome: string
  avatarId?: string | null
  tamanho?: 'sm' | 'md' | 'lg'
}>()

const iniciais = computed(() =>
  props.nome
    .trim()
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map(parte => parte[0] ?? '')
    .join('')
    .toUpperCase() || '?',
)

const src = computed(() => (props.avatarId ? '/api/midias/' + encodeURIComponent(props.avatarId) : ''))
</script>

<template>
  <span class="iniciais" :class="`avatar-${tamanho ?? 'md'}`" aria-hidden="true">
    <img v-if="src" :src="src" alt="" loading="lazy" />
    <template v-else>{{ iniciais }}</template>
  </span>
</template>

<style scoped>
.iniciais {
  display: grid;
  place-items: center;
  border-radius: 50%;
  background-color: var(--bg-selection);
  color: var(--text-selection);
  font-weight: 700;
  overflow: hidden;
  flex-shrink: 0;
}

.avatar-sm {
  width: 2.15rem;
  height: 2.15rem;
  font-size: 0.8rem;
}

.avatar-md {
  width: 2.75rem;
  height: 2.75rem;
  font-size: 0.92rem;
}

.avatar-lg {
  width: 3.75rem;
  height: 3.75rem;
  font-size: 1.15rem;
}

.iniciais img {
  width: 100%;
  height: 100%;
  object-fit: cover;
  display: block;
}
</style>
