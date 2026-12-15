<script setup lang="ts">
import { ref } from 'vue'
import Button from 'primevue/button'
import Textarea from 'primevue/textarea'
import Message from 'primevue/message'
import { ErroDaApi, solicitar } from './api'

interface Resultado {
  resposta: string
  modo: 'artigos' | 'gerado' | 'sem-fontes'
  fontes: { id: string; titulo: string; secao: string; trecho: string }[]
}

const pergunta = ref('')
const resultado = ref<Resultado>()
const ocupado = ref(false)
const erro = ref('')

async function consultar() {
  if (ocupado.value || pergunta.value.trim().length < 3) return
  ocupado.value = true
  resultado.value = undefined
  erro.value = ''
  try {
    resultado.value = await solicitar<Resultado>('/api/ajuda/consultas', 'POST', { pergunta: pergunta.value.trim() })
  } catch (falha) {
    erro.value = falha instanceof ErroDaApi && falha.status === 429
      ? 'A ajuda atingiu o limite de consultas. Tente daqui a pouco.'
      : falha instanceof ErroDaApi && falha.status === 400 ? falha.message
        : 'Não foi possível consultar a ajuda. Tente novamente.'
  } finally {
    ocupado.value = false
  }
}
</script>

<template>
  <section class="painel painel-ajuda" aria-labelledby="titulo-ajuda">
    <h1 id="titulo-ajuda">Ajuda da agenda</h1>
    <form class="formulario" @submit.prevent="consultar">
      <div class="campo">
        <label for="pergunta-ajuda">Qual problema você encontrou?</label>
        <Textarea id="pergunta-ajuda" v-model="pergunta" rows="3" maxlength="300" required
          placeholder="Ex. Meu link de cadastro expirou" aria-describedby="orientacao-ajuda" :disabled="ocupado" />
        <small id="orientacao-ajuda">Use o código do erro ou descreva o problema sem dados pessoais.</small>
      </div>
      <Button label="Consultar ajuda" type="submit" :loading="ocupado" :disabled="pergunta.trim().length < 3" />
    </form>
    <Message v-if="erro" severity="error">{{ erro }}</Message>
    <section v-if="resultado" aria-label="Resultado da consulta" aria-live="polite">
      <p class="resposta-ajuda">{{ resultado.resposta }}</p>
      <details v-for="fonte in resultado.fontes" :key="fonte.id" :open="resultado.modo === 'artigos'">
        <summary>{{ fonte.titulo }} · {{ fonte.secao }}</summary>
        <p class="resposta-ajuda">{{ fonte.trecho }}</p>
      </details>
    </section>
  </section>
</template>
