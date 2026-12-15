<script setup lang="ts">
import { ref } from 'vue'
import BaseButton from '../ui/BaseButton.vue'
import BaseInput from '../ui/BaseInput.vue'
import { ErroDaApi, solicitar } from '../../services/api'

const props = defineProps<{ emailInicial?: string }>()
const emitir = defineEmits<{ entrou: []; cadastrar: []; recuperar: [] }>()

const email = ref(props.emailInicial ?? '')
const senha = ref('')
const erro = ref('')
const entrando = ref(false)

async function entrar() {
  entrando.value = true
  erro.value = ''
  try {
    await solicitar('/api/sessao/entrar', 'POST', { email: email.value, senha: senha.value })
    emitir('entrou')
  } catch (falha) {
    erro.value =
      falha instanceof ErroDaApi && falha.status === 401
        ? 'E-mail ou senha inválidos.'
        : 'Não foi possível entrar. Tente novamente.'
  } finally {
    entrando.value = false
  }
}
</script>

<template>
  <section class="acesso painel" aria-labelledby="titulo-acesso">
    <h1 id="titulo-acesso">Entre na sua agenda</h1>
    <p class="acesso-subtitulo">Acesse seus contatos salvos e preferências com segurança.</p>
    <p v-if="emailInicial" role="status" class="retorno">Conta criada. Entre com sua senha.</p>
    <form class="formulario" @submit.prevent="entrar">
      <BaseInput
        id="email-acesso"
        v-model="email"
        label="E-mail"
        type="email"
        autocomplete="username"
        required
      />
      <BaseInput
        id="senha-acesso"
        v-model="senha"
        label="Senha"
        type="password"
        autocomplete="current-password"
        required
      />
      <p v-if="erro" class="erro" role="alert">{{ erro }}</p>
      <BaseButton type="submit" :loading="entrando">Entrar</BaseButton>
      <div class="acoes-auth">
        <BaseButton variant="ghost" :disabled="entrando" @click="emitir('cadastrar')">
          Criar conta
        </BaseButton>
        <BaseButton variant="ghost" :disabled="entrando" @click="emitir('recuperar')">
          Esqueci minha senha
        </BaseButton>
      </div>
    </form>
  </section>
</template>
