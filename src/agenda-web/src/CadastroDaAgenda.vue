<script setup lang="ts">
import { onMounted, ref } from 'vue'
import Button from 'primevue/button'
import InputText from 'primevue/inputtext'
import Message from 'primevue/message'
import CampoTelefone from './CampoTelefone.vue'
import { ErroDaApi, solicitar } from './api'
import type { NumeroDeTelefone } from './telefone'

const props = defineProps<{ tokenInicial?: string }>()
const emitir = defineEmits<{ voltar: []; concluiu: [string] }>()
const etapa = ref<'email' | 'token' | 'perfil'>(props.tokenInicial ? 'token' : 'email')
const email = ref('')
const token = ref(props.tokenInicial ?? '')
const nome = ref('')
const senha = ref('')
const telefone = ref<NumeroDeTelefone>({ paisIso: 'BR', numeroNacional: '' })
const ocupado = ref(false)
const mensagem = ref('')
const falha = ref('')
const erros = ref<Record<string, string[]>>({})

async function executar(acao: () => Promise<void>) {
  if (ocupado.value) return
  ocupado.value = true
  falha.value = ''
  erros.value = {}
  try {
    await acao()
  } catch (problema) {
    falha.value = problema instanceof ErroDaApi ? problema.message : 'Falha de conexão. Tente novamente.'
    erros.value = problema instanceof ErroDaApi ? problema.problema.errors ?? {} : {}
    if (problema instanceof ErroDaApi && problema.status === 429) falha.value = 'Muitas tentativas. Aguarde e tente novamente.'
  } finally {
    ocupado.value = false
  }
}

function solicitarEmail() {
  return executar(async () => {
    const resposta = await solicitar<{ mensagem: string }>('/api/cadastro/solicitacoes', 'POST', { email: email.value })
    mensagem.value = resposta.mensagem
    etapa.value = 'token'
  })
}

function verificar() {
  return executar(async () => {
    const resposta = await solicitar<{ email: string }>('/api/cadastro/verificacoes', 'POST', { token: token.value.trim() })
    email.value = resposta.email
    etapa.value = 'perfil'
    token.value = ''
    mensagem.value = 'E-mail verificado.'
  })
}

function concluir() {
  return executar(async () => {
    await solicitar('/api/cadastro/conclusoes', 'POST', {
      nome: nome.value, senha: senha.value, telefone: telefone.value,
    })
    emitir('concluiu', email.value)
  })
}

function voltarAoEmail() {
  etapa.value = 'email'
  mensagem.value = ''
  falha.value = ''
  erros.value = {}
  token.value = ''
}

onMounted(() => { if (props.tokenInicial) void verificar() })
</script>

<template>
  <section class="acesso painel" aria-labelledby="titulo-cadastro">
    <h1 id="titulo-cadastro">Criar conta</h1>
    <Message v-if="mensagem" severity="info">{{ mensagem }}</Message>
    <Message v-if="falha" severity="error">{{ falha }}</Message>
    <form v-if="etapa === 'email'" class="formulario" @submit.prevent="solicitarEmail">
      <div class="campo"><label for="cadastro-email">E-mail</label>
        <InputText id="cadastro-email" v-model="email" type="email" autocomplete="email" maxlength="254" required /></div>
      <Button label="Enviar link de verificação" type="submit" :loading="ocupado" />
      <Button label="Já tenho um código" type="button" text :disabled="ocupado" @click="etapa = 'token'" />
    </form>
    <form v-else-if="etapa === 'token'" class="formulario" @submit.prevent="verificar">
      <div class="campo"><label for="cadastro-token">Código de verificação</label>
        <InputText id="cadastro-token" v-model="token" autocomplete="one-time-code" maxlength="100"
          autocapitalize="none" :spellcheck="false" required /></div>
      <Button label="Verificar e-mail" type="submit" :loading="ocupado" />
      <Button label="Solicitar novo link" type="button" text :disabled="ocupado" @click="voltarAoEmail" />
    </form>
    <form v-else class="formulario" @submit.prevent="concluir">
      <div class="campo"><label for="email-verificado">E-mail verificado</label>
        <InputText id="email-verificado" :model-value="email" readonly /></div>
      <div class="campo"><label for="cadastro-nome">Nome</label>
        <InputText id="cadastro-nome" v-model="nome" autocomplete="name" minlength="2" maxlength="120" required />
        <small v-if="erros.nome" class="erro">{{ erros.nome.join(' ') }}</small></div>
      <div class="campo"><label for="cadastro-senha">Senha</label>
        <InputText id="cadastro-senha" v-model="senha" type="password" autocomplete="new-password"
          minlength="8" maxlength="256" aria-describedby="regras-da-senha" required />
        <small id="regras-da-senha">Mínimo de 8 caracteres com maiúscula, minúscula, número e símbolo.</small>
        <small v-if="erros.senha" class="erro">{{ erros.senha.join(' ') }}</small></div>
      <CampoTelefone id="cadastro-telefone" v-model="telefone" :erro="erros.telefone?.join(' ')" :desabilitado="ocupado" />
      <Button label="Concluir cadastro" type="submit" :loading="ocupado" />
      <Button v-if="falha" label="Solicitar novo link" type="button" text :disabled="ocupado" @click="voltarAoEmail" />
    </form>
    <Button label="Voltar para entrar" type="button" severity="secondary" text :disabled="ocupado" @click="emitir('voltar')" />
  </section>
</template>
