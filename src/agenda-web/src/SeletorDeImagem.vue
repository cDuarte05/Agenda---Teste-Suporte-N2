<script setup lang="ts">
import { onUnmounted, ref } from 'vue'
import BaseButton from './components/ui/BaseButton.vue'
import { comprimirImagem, urlDaMidia, type UsoDaImagem } from './imagens'

const props = defineProps<{ id: string; titulo: string; uso: UsoDaImagem; atual?: string | null; desabilitado?: boolean }>()
const emitir = defineEmits<{ selecionar: [File]; remover: []; processar: [boolean] }>()
const previa = ref('')
const erro = ref('')
const processando = ref(false)
let montado = true
onUnmounted(() => { montado = false; if (previa.value) URL.revokeObjectURL(previa.value) })

async function selecionar(evento: Event) {
  const input = evento.target as HTMLInputElement
  const arquivo = input.files?.[0]
  input.value = ''
  if (!arquivo) return
  processando.value = true
  emitir('processar', true)
  erro.value = ''
  try {
    const comprimida = await comprimirImagem(arquivo, props.uso)
    if (!montado) return
    if (previa.value) URL.revokeObjectURL(previa.value)
    previa.value = URL.createObjectURL(comprimida)
    emitir('selecionar', comprimida)
  } catch (falha) {
    erro.value = falha instanceof Error ? falha.message : 'Não foi possível preparar a imagem.'
  } finally {
    processando.value = false
    if (montado) emitir('processar', false)
  }
}

function remover() {
  if (previa.value) URL.revokeObjectURL(previa.value)
  previa.value = ''
  emitir('remover')
}
</script>

<template>
  <div class="campo escolha-imagem">
    <label :for="id">{{ titulo }}</label>
    <img v-if="previa || atual" :src="previa || urlDaMidia(atual!)" alt="Prévia" :class="{ 'previa-papel': uso === 'papel' }" />
    <input :id="id" type="file" accept="image/jpeg,image/png,image/webp" :disabled="processando || desabilitado" @change="selecionar" />
    <small v-if="processando" role="status">Preparando imagem…</small>
    <small v-if="erro" class="erro" role="alert">{{ erro }}</small>
    <BaseButton v-if="previa || atual" variant="ghost" :disabled="processando || desabilitado" @click="remover">Remover imagem</BaseButton>
  </div>
</template>
