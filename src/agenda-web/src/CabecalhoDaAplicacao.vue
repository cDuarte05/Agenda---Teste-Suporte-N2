<script setup lang="ts">
import Button from 'primevue/button'
defineProps<{ conectado: boolean }>()
const emitir = defineEmits<{ sair: [] }>()
</script>

<template>
  <header class="cabecalho">
    <div class="largura barra">
      <span class="marca">Agenda telefônica</span>
      <Button v-if="conectado" label="Sair" severity="secondary" text @click="emitir('sair')" />
    </div>
  </header>
</template>
