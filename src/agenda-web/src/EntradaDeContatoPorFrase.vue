<script setup lang="ts">
import { ref } from 'vue'
import BaseAlert from './components/ui/BaseAlert.vue'
import BaseButton from './components/ui/BaseButton.vue'
import { solicitar, type DadosContato } from './services/api'

const props = defineProps<{ desabilitada: boolean }>()
const emitir = defineEmits<{ preencher: [DadosContato] }>()
const frase = ref('')
const ocupado = ref(false)
const erro = ref('')

async function preencher() {
  if (ocupado.value || props.desabilitada || !frase.value.trim()) return
  ocupado.value = true
  erro.value = ''
  try {
    const dados = await solicitar<DadosContato>('/api/contatos/rascunhos', 'POST', { frase: frase.value.trim() })
    emitir('preencher', dados)
  } catch (falha) {
    erro.value = falha instanceof Error ? falha.message : 'Não foi possível extrair os dados da frase.'
  } finally {
    ocupado.value = false
  }
}
</script>

<template>
  <details class="entrada-por-frase">
    <summary>Preencher por frase</summary>
    <div class="campo">
      <label for="frase-contato">Descreva o contato</label>
      <input
        id="frase-contato"
        v-model="frase"
        maxlength="400"
        placeholder="Adicione Henrique com telefone (11) 98765-4321 e e-mail henrique@example.com"
        :disabled="desabilitada || ocupado"
        @keydown.enter.prevent="preencher"
      />
      <BaseButton variant="secondary" :loading="ocupado" :disabled="desabilitada || !frase.trim()" @click="preencher">
        Preencher formulário
      </BaseButton>
      <BaseAlert v-if="erro" severity="error">{{ erro }}</BaseAlert>
    </div>
  </details>
</template>
