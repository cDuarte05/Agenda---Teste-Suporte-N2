<script setup lang="ts">
import { onUnmounted, ref } from 'vue'
import BaseButton from '../ui/BaseButton.vue'
import { comprimirImagem, formatarTamanhoKb, urlDaMidia, type UsoDaImagem } from '../../utils/imagens'

const props = defineProps<{
  id: string
  titulo: string
  uso: UsoDaImagem
  atual?: string | null
  desabilitado?: boolean
}>()

const emitir = defineEmits<{
  selecionar: [File]
  remover: []
  processar: [boolean]
}>()

const previa = ref('')
const tamanhoTexto = ref('')
const erro = ref('')
const processando = ref(false)
let montado = true

onUnmounted(() => {
  montado = false
  if (previa.value) URL.revokeObjectURL(previa.value)
})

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
    tamanhoTexto.value = formatarTamanhoKb(comprimida.size)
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
  tamanhoTexto.value = ''
  emitir('remover')
}
</script>

<template>
  <div class="campo escolha-imagem">
    <label :for="id">{{ titulo }}</label>
    <div v-if="previa || atual" class="previa-linha">
      <img
        :src="previa || urlDaMidia(atual!)"
        alt="Prévia"
        :class="{ 'previa-papel': uso === 'papel' }"
      />
      <span v-if="tamanhoTexto" class="campo-dica">Otimizada: {{ tamanhoTexto }}</span>
    </div>
    <input
      :id="id"
      type="file"
      accept="image/jpeg,image/png,image/webp"
      :disabled="processando || desabilitado"
      @change="selecionar"
    />
    <small class="campo-dica">
      {{ uso === 'avatar' ? 'Redimensionada automaticamente para até 256×256 px (~50 KB).' : 'Redimensionada automaticamente para até 1280 px (~150 KB).' }}
    </small>
    <small v-if="processando" role="status">Preparando imagem…</small>
    <small v-if="erro" class="erro" role="alert">{{ erro }}</small>
    <BaseButton
      v-if="previa || atual"
      variant="secondary"
      size="sm"
      :disabled="processando || desabilitado"
      @click="remover"
    >
      Remover imagem
    </BaseButton>
  </div>
</template>

<style scoped>
.escolha-imagem {
  margin-top: 0.75rem;
}

.previa-linha {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  flex-wrap: wrap;
}

.previa-linha img {
  width: 3.75rem;
  height: 3.75rem;
  object-fit: cover;
  border-radius: var(--radius-sm);
  border: 1px solid var(--border-subtle);
}

.previa-linha img.previa-papel {
  width: min(100%, 14rem);
  height: 5rem;
}
</style>
