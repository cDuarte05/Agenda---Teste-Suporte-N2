<script setup lang="ts">
import Button from 'primevue/button'
import type { Contato } from './api'
defineProps<{ contatos: Contato[] }>()
const emitir = defineEmits<{ editar: [Contato]; excluir: [Contato] }>()
</script>

<template>
  <ul class="lista" aria-label="Contatos">
    <li v-for="contato in contatos" :key="contato.id" class="contato">
      <span class="iniciais" aria-hidden="true">{{ contato.nome.split(/\s+/).slice(0, 2).map(p => p[0]).join('').toUpperCase() }}</span>
      <div class="identificacao">
        <strong>{{ contato.nome }}</strong>
        <a :href="'mailto:' + contato.email">{{ contato.email }}</a>
      </div>
      <a class="telefone" :href="'tel:' + contato.telefone">{{ contato.telefone }}</a>
      <div class="acoes">
        <Button label="Editar" text size="small" :aria-label="'Editar ' + contato.nome" @click="emitir('editar', contato)" />
        <Button label="Excluir" severity="danger" text size="small" :aria-label="'Excluir ' + contato.nome" @click="emitir('excluir', contato)" />
      </div>
    </li>
  </ul>
</template>
