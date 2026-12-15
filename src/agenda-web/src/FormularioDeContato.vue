<script setup lang="ts">
import { reactive, ref } from 'vue'
import Button from 'primevue/button'
import InputText from 'primevue/inputtext'
import { parsePhoneNumberFromString } from 'libphonenumber-js/max'
import EntradaDeContatoPorFrase from './EntradaDeContatoPorFrase.vue'
import CampoTelefone from './CampoTelefone.vue'
import SeletorDeImagem from './SeletorDeImagem.vue'
import { deTelefone, telefoneCanonico } from './telefone'
import type { Contato, DadosContato } from './api'

const props = defineProps<{
  inicial: (DadosContato & Partial<Pick<Contato, 'avatarId'>>) | null
  erros: Record<string, string[]>
  salvando: boolean
}>()
const emitir = defineEmits<{ salvar: [DadosContato]; cancelar: []; imagem: [File | null] }>()
const dados = reactive<DadosContato>({ nome: '', email: '', telefone: '', ...props.inicial })
const telefone = ref(deTelefone(dados.telefone, dados.paisTelefone))
const revisao = ref(false)

function preencher(rascunho: DadosContato) {
  if (rascunho.nome) dados.nome = rascunho.nome
  if (rascunho.email) dados.email = rascunho.email
  if (rascunho.telefone) {
    const pais = parsePhoneNumberFromString(rascunho.telefone, 'BR')?.country ?? 'BR'
    telefone.value = deTelefone(rascunho.telefone, pais)
  }
  revisao.value = true
}

const preparandoFoto = ref(false)
const campos = [
  { nome: 'nome', rotulo: 'Nome', tipo: 'text', maximo: 120, exemplo: 'Ex. Ana Lima' },
  { nome: 'email', rotulo: 'E-mail', tipo: 'email', maximo: 254, exemplo: 'ana@example.com' },
] as const
</script>

<template>
  <form class="formulario" @submit.prevent="!preparandoFoto && emitir('salvar', {
    ...dados, telefone: telefoneCanonico(telefone), paisTelefone: telefone.paisIso,
  })">
    <EntradaDeContatoPorFrase v-if="!inicial" :desabilitada="salvando" @preencher="preencher" />
    <p v-if="revisao" role="status">Revise os campos antes de salvar.</p>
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
    <CampoTelefone id="telefone" v-model="telefone" :erro="erros.telefone?.join(' ')" :desabilitado="salvando" />
    <SeletorDeImagem id="avatar-contato" titulo="Foto do contato (opcional)" uso="avatar" :atual="inicial?.avatarId"
      :desabilitado="salvando" @selecionar="arquivo => emitir('imagem', arquivo)" @remover="emitir('imagem', null)"
      @processar="valor => preparandoFoto = valor" />
    <div class="acoes">
      <Button label="Cancelar" severity="secondary" text type="button" :disabled="salvando" @click="emitir('cancelar')" />
      <Button label="Salvar contato" type="submit" :loading="salvando" :disabled="preparandoFoto" />
    </div>
  </form>
</template>
