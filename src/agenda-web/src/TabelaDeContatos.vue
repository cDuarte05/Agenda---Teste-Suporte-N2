<script setup lang="ts">
import BaseButton from './components/ui/BaseButton.vue'
import type { Contato } from './services/api'
import { exibirTelefone } from './telefone'
import { urlDaMidia } from './imagens'
defineProps<{ contatos: Contato[] }>()
const emitir = defineEmits<{ editar: [Contato]; excluir: [Contato] }>()
</script>

<template>
  <ul class="lista" aria-label="Contatos">
    <li v-for="contato in contatos" :key="contato.id" class="contato">
      <span class="iniciais" aria-hidden="true">
        <img v-if="contato.avatarId" :src="urlDaMidia(contato.avatarId)" alt="" loading="lazy" />
        <template v-else>{{ contato.nome.split(/\s+/).slice(0, 2).map(p => p[0]).join('').toUpperCase() }}</template>
      </span>
      <div class="identificacao">
        <strong>{{ contato.nome }}</strong>
        <a :href="'mailto:' + contato.email">{{ contato.email }}</a>
      </div>
      <a class="telefone" :href="'tel:' + contato.telefone">{{ exibirTelefone(contato.telefone, contato.paisTelefone) }}</a>
      <div class="acoes">
        <BaseButton variant="ghost" size="sm" :aria-label="'Editar ' + contato.nome" @click="emitir('editar', contato)">Editar</BaseButton>
        <BaseButton variant="ghost" size="sm" :aria-label="'Excluir ' + contato.nome" @click="emitir('excluir', contato)">Excluir</BaseButton>
      </div>
    </li>
  </ul>
</template>
