<script setup lang="ts">
import { onMounted, ref } from 'vue'
import BaseAlert from '../ui/BaseAlert.vue'
import BaseButton from '../ui/BaseButton.vue'
import BaseInput from '../ui/BaseInput.vue'
import CampoTelefone from '../telefone/CampoTelefone.vue'
import { ErroDaApi, solicitar } from '../../services/api'
import type { NumeroDeTelefone } from '../../utils/telefone'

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
    if (problema instanceof ErroDaApi && problema.status === 429) {
      falha.value = 'Muitas tentativas. Aguarde e tente novamente.'
    }
  } finally {
    ocupado.value = false
  }
}

function solicitarEmail() {
  return executar(async () => {
    const resposta = await solicitar<{ mensagem: string }>('/api/cadastro/solicitacoes', 'POST', {
      email: email.value,
    })
    mensagem.value = resposta.mensagem
    etapa.value = 'token'
  })
}

function verificar() {
  return executar(async () => {
    const resposta = await solicitar<{ email: string }>('/api/cadastro/verificacoes', 'POST', {
      token: token.value.trim(),
    })
    email.value = resposta.email
    etapa.value = 'perfil'
    token.value = ''
    mensagem.value = 'E-mail verificado.'
  })
}

function concluir() {
  return executar(async () => {
    await solicitar('/api/cadastro/conclusoes', 'POST', {
      nome: nome.value,
      senha: senha.value,
      telefone: telefone.value,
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

onMounted(() => {
  if (props.tokenInicial) void verificar()
})
</script>

<template>
  <section class="acesso painel" aria-labelledby="titulo-cadastro">
    <h1 id="titulo-cadastro">Criar conta</h1>
    <BaseAlert v-if="mensagem" severity="info">{{ mensagem }}</BaseAlert>
    <BaseAlert v-if="falha" severity="error">{{ falha }}</BaseAlert>

    <form v-if="etapa === 'email'" class="formulario" @submit.prevent="solicitarEmail">
      <BaseInput
        id="cadastro-email"
        v-model="email"
        label="E-mail"
        type="email"
        autocomplete="email"
        maxlength="254"
        required
      />
      <BaseButton type="submit" :loading="ocupado">Enviar link de verificação</BaseButton>
      <BaseButton variant="ghost" :disabled="ocupado" @click="etapa = 'token'">
        Já tenho um código
      </BaseButton>
    </form>

    <form v-else-if="etapa === 'token'" class="formulario" @submit.prevent="verificar">
      <BaseInput
        id="cadastro-token"
        v-model="token"
        label="Código de verificação"
        autocomplete="one-time-code"
        maxlength="100"
        autocapitalize="none"
        :spellcheck="false"
        required
      />
      <BaseButton type="submit" :loading="ocupado">Verificar e-mail</BaseButton>
      <BaseButton variant="ghost" :disabled="ocupado" @click="voltarAoEmail">
        Solicitar novo link
      </BaseButton>
    </form>

    <form v-else class="formulario" @submit.prevent="concluir">
      <BaseInput id="email-verificado" :model-value="email" label="E-mail verificado" readonly />
      <BaseInput
        id="cadastro-nome"
        v-model="nome"
        label="Nome"
        autocomplete="name"
        minlength="2"
        maxlength="120"
        :erro="erros.nome?.join(' ')"
        required
      />
      <BaseInput
        id="cadastro-senha"
        v-model="senha"
        label="Senha"
        type="password"
        autocomplete="new-password"
        minlength="8"
        maxlength="256"
        dica="Mínimo de 8 caracteres com maiúscula, minúscula, número e símbolo."
        :erro="erros.senha?.join(' ')"
        required
      />
      <CampoTelefone
        id="cadastro-telefone"
        v-model="telefone"
        :erro="erros.telefone?.join(' ')"
        :desabilitado="ocupado"
      />
      <BaseButton type="submit" :loading="ocupado">Concluir cadastro</BaseButton>
      <BaseButton v-if="falha" variant="ghost" :disabled="ocupado" @click="voltarAoEmail">
        Solicitar novo link
      </BaseButton>
    </form>

    <div class="acoes-auth">
      <BaseButton variant="ghost" :disabled="ocupado" @click="emitir('voltar')">
        Voltar para entrar
      </BaseButton>
    </div>
  </section>
</template>
