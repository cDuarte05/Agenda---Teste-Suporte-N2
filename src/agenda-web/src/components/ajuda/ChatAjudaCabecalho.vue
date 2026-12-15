<script setup lang="ts">
import BaseButton from '../ui/BaseButton.vue'

defineProps<{
  temMensagens: boolean
}>()

const emitir = defineEmits<{
  limpar: []
  fechar: []
}>()
</script>

<template>
  <header class="chat-cabecalho">
    <div class="chat-identidade">
      <span class="chat-avatar" aria-hidden="true">☎</span>
      <div>
        <strong class="chat-titulo">Ajuda da Agenda</strong>
        <span class="chat-status">
          <span class="chat-ponto" aria-hidden="true" />
          Assistente disponível
        </span>
      </div>
    </div>
    <div class="chat-cabecalho-acoes">
      <BaseButton
        v-if="temMensagens"
        variant="ghost"
        size="sm"
        aria-label="Limpar conversa"
        @click="emitir('limpar')"
      >
        Limpar
      </BaseButton>
      <BaseButton variant="ghost" size="sm" aria-label="Fechar ajuda" @click="emitir('fechar')">
        ✕
      </BaseButton>
    </div>
  </header>
</template>

<style scoped>
.chat-cabecalho {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.5rem;
  padding: 0.75rem 0.9rem;
  border-bottom: 1px solid var(--border-subtle);
  background-color: var(--bg-surface-elevated);
}

.chat-identidade {
  display: flex;
  align-items: center;
  gap: 0.6rem;
  min-width: 0;
}

.chat-avatar {
  display: grid;
  place-items: center;
  width: 2.2rem;
  height: 2.2rem;
  border-radius: 50%;
  background-color: var(--accent);
  color: var(--accent-text);
  font-size: 0.95rem;
  flex-shrink: 0;
}

.chat-titulo {
  display: block;
  font-size: 0.96rem;
  line-height: 1.2;
}

.chat-status {
  display: inline-flex;
  align-items: center;
  gap: 0.35rem;
  font-size: 0.78rem;
  color: var(--text-secondary);
}

.chat-ponto {
  width: 0.48rem;
  height: 0.48rem;
  border-radius: 50%;
  background-color: var(--accent);
}

.chat-cabecalho-acoes {
  display: flex;
  align-items: center;
  gap: 0.25rem;
}
</style>
