<script setup lang="ts">
import { ref } from 'vue'
import Textarea from 'primevue/textarea'
import BaseButton from '../ui/BaseButton.vue'

const props = defineProps<{
  ocupado?: boolean
}>()

const emitir = defineEmits<{
  enviar: [string]
}>()

const texto = ref('')

function submeter() {
  const limpo = texto.value.trim()
  if (!limpo || props.ocupado) return
  texto.value = ''
  emitir('enviar', limpo)
}

function aoPressionarEnter(evento: KeyboardEvent) {
  if (evento.shiftKey || evento.isComposing) return
  evento.preventDefault()
  submeter()
}
</script>

<template>
  <form class="chat-entrada" @submit.prevent="submeter">
    <Textarea
      v-model="texto"
      auto-resize
      rows="1"
      maxlength="300"
      aria-label="Digite sua dúvida sobre a agenda"
      placeholder="Ex.: Como cadastrar um contato com DDI ou trocar o papel de parede?"
      :disabled="ocupado"
      @keydown.enter="aoPressionarEnter"
    />
    <BaseButton type="submit" :loading="ocupado" :disabled="!texto.trim()">
      Enviar
    </BaseButton>
  </form>
</template>

<style scoped>
.chat-entrada {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  gap: 0.45rem;
  align-items: end;
  padding: 0.65rem 0.85rem;
  border-top: 1px solid var(--border-subtle);
  background-color: var(--bg-surface-elevated);
}

.chat-entrada :deep(.p-textarea) {
  resize: none;
  min-height: 44px;
  max-height: 6.5rem;
}
</style>
