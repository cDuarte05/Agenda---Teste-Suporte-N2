<script setup lang="ts">
import BaseButton from '../ui/BaseButton.vue'

defineProps<{
  aba: 'contatos' | 'perfil'
}>()

const emitir = defineEmits<{
  selecionar: ['contatos' | 'perfil']
}>()
</script>

<template>
  <nav class="navegacao-agenda" aria-label="Seções da agenda">
    <BaseButton
      variant="ghost"
      :aria-current="aba === 'contatos' ? 'page' : undefined"
      @click="emitir('selecionar', 'contatos')"
    >
      Contatos
    </BaseButton>
    <BaseButton
      variant="ghost"
      :aria-current="aba === 'perfil' ? 'page' : undefined"
      @click="emitir('selecionar', 'perfil')"
    >
      Meu Perfil
    </BaseButton>
  </nav>
</template>
