<script setup lang="ts">
import { defineAsyncComponent, ref } from 'vue'
import type { DadosContato } from '../../services/api'
import type { AcaoAssistidaChat } from './ChatAjudaMensagens.vue'
import type { ContextoTela } from './ChatAjudaSugestoes.vue'

const ChatAjudaPainel = defineAsyncComponent(() => import('./ChatAjudaPainel.vue'))

defineProps<{
  conectado: boolean
  contexto: ContextoTela
}>()

const emitir = defineEmits<{
  acao: [AcaoAssistidaChat['id']]
  rascunho: [DadosContato]
  buscar: [string]
}>()

const aberto = ref(false)
const bolha = ref<HTMLButtonElement | null>(null)

function fechar() {
  aberto.value = false
  bolha.value?.focus()
}
</script>

<template>
  <div class="chat-widget" :class="{ 'chat-widget-conectado': conectado }">
    <Transition name="fade-slide">
      <ChatAjudaPainel
        v-if="aberto"
        :conectado="conectado"
        :contexto="contexto"
        @fechar="fechar"
        @acao="id => { emitir('acao', id); aberto = false }"
        @rascunho="dados => { emitir('rascunho', dados); aberto = false }"
        @buscar="termo => { emitir('buscar', termo); aberto = false }"
      />
    </Transition>

    <button
      type="button"
      ref="bolha"
      class="chat-bolha"
      :aria-expanded="aberto"
      :aria-label="aberto ? 'Fechar chat de ajuda' : 'Abrir chat de ajuda'"
      @click="aberto = !aberto"
    >
      <span aria-hidden="true">{{ aberto ? '✕' : '💬' }}</span>
      <span class="chat-bolha-texto">{{ aberto ? 'Fechar' : 'Ajuda' }}</span>
    </button>
  </div>
</template>

<style scoped>
.chat-widget {
  position: fixed;
  right: 0.9rem;
  bottom: max(0.9rem, env(safe-area-inset-bottom));
  z-index: 45;
  display: grid;
  justify-items: end;
  gap: 0.65rem;
}

.chat-widget-conectado {
  bottom: calc(4.35rem + env(safe-area-inset-bottom));
}

.chat-bolha {
  display: inline-flex;
  align-items: center;
  gap: 0.45rem;
  min-height: 48px;
  padding: 0 1rem;
  border: 0;
  border-radius: 999px;
  background-color: var(--accent);
  color: var(--accent-text);
  font-weight: 700;
  font-size: 0.94rem;
  box-shadow: var(--shadow-md);
  cursor: pointer;
  transition: transform 140ms ease, background-color 140ms ease;
}

.chat-bolha:hover {
  background-color: var(--accent-hover);
  transform: translateY(-1px);
}

@media (min-width: 900px) {
  .chat-widget-conectado {
    bottom: 1.35rem;
    right: 1.35rem;
  }
}

@media (prefers-reduced-motion: reduce) {
  .chat-bolha {
    transition: none;
  }
}
</style>
