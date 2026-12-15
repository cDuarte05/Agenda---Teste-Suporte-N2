<script setup lang="ts">
import { ref } from 'vue'
import Button from 'primevue/button'
import InputText from 'primevue/inputtext'
import { ErroDaApi, solicitar } from './api'
const props = defineProps<{ emailInicial?: string }>()
const emitir = defineEmits<{ entrou: []; cadastrar: [] }>()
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
    erro.value = falha instanceof ErroDaApi && falha.status === 401
      ? 'E-mail ou senha inválidos.' : 'Não foi possível entrar. Tente novamente.'
  } finally {
    entrando.value = false
  }
}
</script>

<template>
  <section class="acesso painel" aria-labelledby="titulo-acesso">
    <h1 id="titulo-acesso">Entre na sua agenda</h1>
    <p v-if="emailInicial" role="status">Conta criada. Entre com sua senha.</p>
    <form class="formulario" @submit.prevent="entrar">
      <div class="campo"><label for="email-acesso">E-mail</label><InputText id="email-acesso" v-model="email" type="email" autocomplete="username" required /></div>
      <div class="campo"><label for="senha-acesso">Senha</label><InputText id="senha-acesso" v-model="senha" type="password" autocomplete="current-password" required /></div>
      <p v-if="erro" class="erro" role="alert">{{ erro }}</p>
      <Button label="Entrar" type="submit" :loading="entrando" />
      <Button label="Criar conta" type="button" text :disabled="entrando" @click="emitir('cadastrar')" />
    </form>
  </section>
</template>
