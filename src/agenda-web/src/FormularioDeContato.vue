<script setup lang="ts">
import { reactive } from 'vue'
import Button from 'primevue/button'
import InputText from 'primevue/inputtext'
import type { DadosContato } from './api'

const props = defineProps<{
  inicial: DadosContato | null
  erros: Record<string, string[]>
  salvando: boolean
}>()
const emitir = defineEmits<{ salvar: [DadosContato]; cancelar: [] }>()
const dados = reactive<DadosContato>({ nome: '', email: '', telefone: '', ...props.inicial })
const campos = [
  { nome: 'nome', rotulo: 'Nome', tipo: 'text', maximo: 120, exemplo: 'Ex. Ana Lima' },
  { nome: 'email', rotulo: 'E-mail', tipo: 'email', maximo: 254, exemplo: 'ana@example.com' },
  { nome: 'telefone', rotulo: 'Telefone', tipo: 'tel', maximo: 32, exemplo: '(11) 98765-4321' },
] as const
</script>

<template>
  <form class="formulario" @submit.prevent="emitir('salvar', { ...dados })">
    <div v-for="campo in campos" :key="campo.nome" class="campo">
      <label :for="campo.nome">{{ campo.rotulo }}</label>
      <InputText :id="campo.nome" v-model="dados[campo.nome]" :type="campo.tipo"
        :placeholder="campo.exemplo" :maxlength="campo.maximo" :invalid="!!erros[campo.nome]"
        :aria-describedby="erros[campo.nome] ? 'erro-' + campo.nome : undefined"
        :disabled="salvando" required />
      <small v-if="erros[campo.nome]" :id="'erro-' + campo.nome" class="erro" role="alert">
        {{ erros[campo.nome].join(' ') }}
      </small>
    </div>
    <div class="acoes">
      <Button label="Cancelar" severity="secondary" text type="button" :disabled="salvando" @click="emitir('cancelar')" />
      <Button label="Salvar contato" type="submit" :loading="salvando" />
    </div>
  </form>
</template>
