<script setup lang="ts">
import { onMounted, ref } from 'vue'
import BaseAlert from '../ui/BaseAlert.vue'
import BaseButton from '../ui/BaseButton.vue'
import BaseInput from '../ui/BaseInput.vue'
import { ErroDaApi, solicitar } from '../../services/api'

const props = defineProps<{ tokenInicial?: string }>()
const emitir = defineEmits<{ voltar: []; concluiu: [] }>()

const etapa = ref<'solicitar' | 'token' | 'redefinir'>(props.tokenInicial ? 'token' : 'solicitar')
const email = ref('')
const emailMascarado = ref('')
const token = ref(props.tokenInicial ?? '')
const novaSenha = ref('')
const confirmarSenha = ref('')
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
      falha.value = 'Muitas tentativas. Aguarde alguns minutos e tente novamente.'
    }
  } finally {
    ocupado.value = false
  }
}

function solicitarCodigo() {
  return executar(async () => {
    const resposta = await solicitar<{ mensagem: string }>('/api/recuperacao-senha/solicitacoes', 'POST', {
      email: email.value,
    })
    mensagem.value = resposta.mensagem
    etapa.value = 'token'
  })
}

function validarToken() {
  return executar(async () => {
    const resposta = await solicitar<{ emailMascarado?: string }>(
      '/api/recuperacao-senha/validacoes',
      'POST',
      { token: token.value.trim() },
    )
    emailMascarado.value = resposta.emailMascarado ?? ''
    mensagem.value = 'Código confirmado. Defina sua nova senha.'
    etapa.value = 'redefinir'
  })
}

function redefinir() {
  if (novaSenha.value !== confirmarSenha.value) {
    erros.value = { confirmarSenha: ['As senhas informadas não conferem.'] }
    return
  }
  return executar(async () => {
    await solicitar('/api/recuperacao-senha/redefinicoes', 'POST', {
      token: token.value.trim(),
      novaSenha: novaSenha.value,
      confirmarSenha: confirmarSenha.value,
    })
    emitir('concluiu')
  })
}

function reiniciar() {
  etapa.value = 'solicitar'
  token.value = ''
  novaSenha.value = ''
  confirmarSenha.value = ''
  mensagem.value = ''
  falha.value = ''
  erros.value = {}
}

onMounted(() => {
  if (props.tokenInicial) void validarToken()
})
</script>

<template>
  <section class="acesso painel" aria-labelledby="titulo-recuperacao">
    <h1 id="titulo-recuperacao">Recuperar senha</h1>
    <p class="acesso-subtitulo">Informe seu e-mail para receber o link de redefinição.</p>

    <BaseAlert v-if="mensagem" severity="info">{{ mensagem }}</BaseAlert>
    <BaseAlert v-if="falha" severity="error">{{ falha }}</BaseAlert>

    <form v-if="etapa === 'solicitar'" class="formulario" @submit.prevent="solicitarCodigo">
      <BaseInput
        id="recuperacao-email"
        v-model="email"
        label="E-mail da conta"
        type="email"
        autocomplete="email"
        maxlength="254"
        required
      />
      <BaseButton type="submit" :loading="ocupado">Enviar instruções</BaseButton>
      <BaseButton variant="ghost" :disabled="ocupado" @click="etapa = 'token'">
        Já tenho um código
      </BaseButton>
    </form>

    <form v-else-if="etapa === 'token'" class="formulario" @submit.prevent="validarToken">
      <BaseInput
        id="recuperacao-token"
        v-model="token"
        label="Código de recuperação"
        autocomplete="one-time-code"
        maxlength="1024"
        autocapitalize="none"
        :spellcheck="false"
        required
      />
      <BaseButton type="submit" :loading="ocupado">Validar código</BaseButton>
      <BaseButton variant="ghost" :disabled="ocupado" @click="reiniciar">
        Solicitar novo link
      </BaseButton>
    </form>

    <form v-else class="formulario" @submit.prevent="redefinir">
      <BaseInput v-if="emailMascarado" id="recuperacao-conta" :model-value="emailMascarado" label="Conta" readonly />
      <BaseInput
        id="recuperacao-nova-senha"
        v-model="novaSenha"
        label="Nova senha"
        type="password"
        autocomplete="new-password"
        minlength="8"
        maxlength="256"
        dica="Mínimo de 8 caracteres com maiúscula, minúscula, número e símbolo."
        :erro="erros.novaSenha?.join(' ')"
        required
      />
      <BaseInput
        id="recuperacao-confirmar-senha"
        v-model="confirmarSenha"
        label="Confirmar nova senha"
        type="password"
        autocomplete="new-password"
        minlength="8"
        maxlength="256"
        :erro="erros.confirmarSenha?.join(' ')"
        required
      />
      <BaseButton type="submit" :loading="ocupado">Salvar nova senha</BaseButton>
    </form>

    <div class="acoes-auth">
      <BaseButton variant="ghost" :disabled="ocupado" @click="emitir('voltar')">
        Voltar para entrar
      </BaseButton>
    </div>
  </section>
</template>
