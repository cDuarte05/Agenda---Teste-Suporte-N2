<script setup lang="ts">
export type ContextoTela = 'acesso' | 'cadastro' | 'recuperar' | 'contatos' | 'perfil'

const props = defineProps<{
  contexto: ContextoTela
  desabilitado?: boolean
}>()

const emitir = defineEmits<{ selecionar: [string] }>()

const sugestoesPorContexto: Record<ContextoTela, string[]> = {
  acesso: [
    'Esqueci minha senha',
    'Como criar uma conta?',
    'Não consigo entrar na agenda',
  ],
  cadastro: [
    'Link de cadastro expirado',
    'Como escolher o DDI do telefone?',
    'E-mail já cadastrado',
  ],
  recuperar: [
    'Como redefinir minha senha?',
    'Link expirado na recuperação',
    'Voltar para entrar',
  ],
  contatos: [
    'Como cadastrar um contato por frase?',
    'Como usar telefone com DDI?',
    'Erro de e-mail já cadastrado',
  ],
  perfil: [
    'Como trocar tema e papel de parede?',
    'Como funciona a compressão de fotos?',
    'Como alterar minha senha?',
  ],
}
</script>

<template>
  <div class="sugestoes" aria-label="Sugestões rápidas">
    <button
      v-for="sugestao in sugestoesPorContexto[props.contexto]"
      :key="sugestao"
      type="button"
      class="chip-sugestao"
      :disabled="desabilitado"
      @click="emitir('selecionar', sugestao)"
    >
      {{ sugestao }}
    </button>
  </div>
</template>

<style scoped>
.sugestoes {
  display: flex;
  flex-wrap: wrap;
  gap: 0.4rem;
  padding: 0.55rem 0.85rem;
  border-top: 1px solid var(--border-subtle);
  background-color: var(--bg-surface);
}

.chip-sugestao {
  min-height: 36px;
  padding: 0.35rem 0.7rem;
  border-radius: 999px;
  border: 1px solid var(--border-control);
  background-color: var(--bg-subtle);
  color: var(--text-primary);
  font-size: 0.82rem;
  font-weight: 500;
  cursor: pointer;
  text-align: left;
  transition: background-color 120ms ease;
}

.chip-sugestao:hover:not(:disabled) {
  background-color: var(--bg-selection);
  color: var(--text-selection);
}

.chip-sugestao:disabled {
  opacity: 0.55;
  cursor: not-allowed;
}
</style>
