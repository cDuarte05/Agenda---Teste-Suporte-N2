<script setup lang="ts">
import { computed, nextTick } from 'vue'
import InputText from 'primevue/inputtext'
import type { CountryCode } from 'libphonenumber-js'
import SeletorDdi from './SeletorDdi.vue'
import { apenasDigitos, formatarTelefone, limiteNacional, type NumeroDeTelefone } from '../../utils/telefone'

defineProps<{
  id: string
  erro?: string
  desabilitado?: boolean
}>()

const numero = defineModel<NumeroDeTelefone>({ required: true })
const visual = computed(() => formatarTelefone(numero.value))

const limiteVisual = computed(
  () =>
    formatarTelefone({
      paisIso: numero.value.paisIso,
      numeroNacional: '2'.repeat(limiteNacional(numero.value.paisIso)),
    }).length + (numero.value.paisIso === 'BR' ? 0 : 4),
)

function trocarPais(paisIso: CountryCode) {
  if (paisIso !== numero.value.paisIso) {
    numero.value = {
      paisIso,
      numeroNacional: numero.value.numeroNacional.slice(0, limiteNacional(paisIso)),
    }
  }
}

function editar(evento: Event) {
  const campo = evento.target as HTMLInputElement
  const paisIso = numero.value.paisIso
  const antesDoCursor = apenasDigitos(
    campo.value.slice(0, campo.selectionStart ?? campo.value.length),
  ).length

  numero.value = {
    paisIso,
    numeroNacional: apenasDigitos(campo.value).slice(0, limiteNacional(paisIso)),
  }

  void nextTick(() => {
    campo.value = visual.value
    let indice = 0
    let digitos = 0
    while (indice < campo.value.length && digitos < antesDoCursor) {
      if (/[0-9]/.test(campo.value.charAt(indice))) digitos++
      indice++
    }
    campo.setSelectionRange(indice, indice)
  })
}
</script>

<template>
  <div class="campo">
    <label :for="id">Telefone</label>
    <div class="linha-telefone">
      <SeletorDdi :pais="numero.paisIso" :desabilitado="desabilitado" @selecionar="trocarPais" />
      <InputText
        :id="id"
        :model-value="visual"
        type="tel"
        inputmode="tel"
        autocomplete="tel-national"
        class="tabular"
        fluid
        :maxlength="limiteVisual"
        :invalid="!!erro"
        :aria-describedby="erro ? `${id}-erro` : undefined"
        :disabled="desabilitado"
        required
        @input="editar"
      />
    </div>
    <small v-if="erro" :id="`${id}-erro`" class="erro" role="alert">{{ erro }}</small>
  </div>
</template>

<style scoped>
.linha-telefone {
  display: grid;
  grid-template-columns: auto minmax(0, 1fr);
  gap: 0.5rem;
  align-items: start;
}
</style>
