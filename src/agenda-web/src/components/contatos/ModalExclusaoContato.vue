<script setup lang="ts">
import BaseAlert from '../ui/BaseAlert.vue'
import BaseButton from '../ui/BaseButton.vue'
import BaseModal from '../ui/BaseModal.vue'
import type { Contato } from '../../services/api'

defineProps<{
  contato: Contato | null
  ocupado: boolean
  erro?: string
}>()

const emitir = defineEmits<{
  confirmar: []
  cancelar: []
}>()
</script>

<template>
  <BaseModal
    :visible="!!contato"
    title="Excluir contato"
    :closable="!ocupado"
    :close-on-escape="!ocupado"
    @update:visible="visivel => { if (!visivel) emitir('cancelar') }"
  >
    <p>
      Excluir <strong>{{ contato?.nome }}</strong> da sua agenda?
    </p>
    <BaseAlert v-if="erro" severity="error">{{ erro }}</BaseAlert>
    <div class="acoes">
      <BaseButton variant="ghost" :disabled="ocupado" @click="emitir('cancelar')">Cancelar</BaseButton>
      <BaseButton variant="danger" :loading="ocupado" @click="emitir('confirmar')">Excluir contato</BaseButton>
    </div>
  </BaseModal>
</template>
