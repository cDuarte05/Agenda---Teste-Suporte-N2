<script setup lang="ts">
import BaseButton from '../ui/BaseButton.vue'

defineProps<{
  conectado: boolean
  ehEscuro?: boolean
}>()

const emitir = defineEmits<{
  sair: []
  alternarTema: []
}>()
</script>

<template>
  <header class="cabecalho">
    <div class="largura barra">
      <span class="marca">
        <span class="marca-icone" aria-hidden="true">☎</span>
        <span>Agenda telefônica</span>
      </span>
      <div v-if="conectado" class="cabecalho-acoes">
        <BaseButton
          variant="ghost"
          size="sm"
          :aria-label="ehEscuro ? 'Ativar tema claro' : 'Ativar tema escuro'"
          @click="emitir('alternarTema')"
        >
          {{ ehEscuro ? '☀ Claro' : '🌙 Escuro' }}
        </BaseButton>
        <BaseButton variant="secondary" size="sm" @click="emitir('sair')">
          Sair
        </BaseButton>
      </div>
    </div>
  </header>
</template>
