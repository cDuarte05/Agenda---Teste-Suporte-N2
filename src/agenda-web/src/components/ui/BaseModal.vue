<script setup lang="ts">
import { nextTick, onUnmounted, ref, watch } from 'vue'

const props = withDefaults(
  defineProps<{
    visible: boolean
    title: string
    variant?: 'dialog' | 'sheet'
    closable?: boolean
    closeOnEscape?: boolean
  }>(),
  {
    variant: 'dialog',
    closable: true,
    closeOnEscape: true,
  },
)

const emitir = defineEmits<{
  'update:visible': [boolean]
  show: []
  hide: []
}>()

const painel = ref<HTMLElement | null>(null)
let focoAnterior: HTMLElement | null = null

function fechar() {
  if (!props.closable) return
  emitir('update:visible', false)
}

function aoPressionarTecla(evento: KeyboardEvent) {
  if (evento.key !== 'Escape' || evento.isComposing || !props.closeOnEscape || !props.closable) return
  evento.preventDefault()
  evento.stopPropagation()
  fechar()
}

watch(
  () => props.visible,
  async aberto => {
    if (aberto) {
      focoAnterior = document.activeElement as HTMLElement | null
      await nextTick()
      painel.value?.focus()
      emitir('show')
    } else {
      emitir('hide')
      focoAnterior?.focus?.()
      focoAnterior = null
    }
  },
)

onUnmounted(() => {
  focoAnterior = null
})
</script>

<template>
  <Teleport to="body">
    <Transition name="fade-slide">
      <div
        v-if="visible"
        class="modal-backdrop"
        :class="{ 'modal-sheet-backdrop': variant === 'sheet' }"
        @click.self="fechar"
        @keydown="aoPressionarTecla"
      >
        <section
          ref="painel"
          role="dialog"
          aria-modal="true"
          :aria-label="title"
          tabindex="-1"
          class="modal-card painel"
          :class="{ 'modal-sheet': variant === 'sheet' }"
        >
          <header class="modal-cabecalho">
            <h2>{{ title }}</h2>
            <button
              v-if="closable"
              type="button"
              class="modal-fechar"
              aria-label="Fechar janela"
              @click="fechar"
            >
              ✕
            </button>
          </header>
          <div class="modal-corpo">
            <slot />
          </div>
        </section>
      </div>
    </Transition>
  </Teleport>
</template>

<style scoped>
.modal-backdrop {
  position: fixed;
  inset: 0;
  z-index: 60;
  display: grid;
  place-items: center;
  padding: 1rem;
  background-color: var(--backdrop);
}

.modal-sheet-backdrop {
  align-items: end;
  padding: 0;
}

.modal-card {
  width: min(31rem, 100%);
  max-height: min(90dvh, 44rem);
  display: flex;
  flex-direction: column;
  overflow: hidden;
  background-color: var(--bg-surface);
  border: 1px solid var(--border-subtle);
  box-shadow: var(--shadow-lg);
}

.modal-sheet {
  width: 100%;
  max-width: 100%;
  max-height: 85dvh;
  border-bottom-left-radius: 0;
  border-bottom-right-radius: 0;
  padding-bottom: env(safe-area-inset-bottom);
}

.modal-cabecalho {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.75rem;
  padding: 1rem 1.25rem;
  border-bottom: 1px solid var(--border-subtle);
}

.modal-fechar {
  min-width: 44px;
  min-height: 44px;
  display: grid;
  place-items: center;
  border: 0;
  border-radius: var(--radius-sm);
  background: transparent;
  color: var(--text-secondary);
  cursor: pointer;
}

.modal-fechar:hover {
  background-color: var(--bg-subtle);
  color: var(--text-primary);
}

.modal-corpo {
  padding: 1.15rem 1.25rem;
  overflow-y: auto;
}
</style>
