<script setup lang="ts">
import BaseButton from '../ui/BaseButton.vue'
import type { FonteDeSuporte, ResultadoDeAjuda } from '../../services/api'

export interface AcaoAssistidaChat {
  id: 'novo-contato' | 'perfil' | 'alternar-tema' | 'recuperar-senha'
  rotulo: string
}

export interface MensagemChat {
  id: string
  autor: 'usuario' | 'assistente'
  texto: string
  horario: string
  fontes?: FonteDeSuporte[]
  modo?: ResultadoDeAjuda['modo']
  acoes?: AcaoAssistidaChat[]
}

defineProps<{
  mensagens: MensagemChat[]
  digitando: boolean
}>()

const emitir = defineEmits<{
  executarAcao: [AcaoAssistidaChat['id']]
}>()
</script>

<template>
  <div class="chat-lista" role="log" aria-live="polite" aria-label="Conversa de ajuda">
    <article
      v-for="item in mensagens"
      :key="item.id"
      class="bolha-linha"
      :class="item.autor === 'usuario' ? 'bolha-usuario' : 'bolha-assistente'"
    >
      <div class="bolha">
        <p class="bolha-texto">{{ item.texto }}</p>

        <div v-if="item.acoes?.length" class="bolha-acoes">
          <BaseButton
            v-for="acao in item.acoes"
            :key="acao.id"
            variant="secondary"
            size="sm"
            @click="emitir('executarAcao', acao.id)"
          >
            {{ acao.rotulo }}
          </BaseButton>
        </div>

        <div v-if="item.fontes?.length" class="bolha-fontes">
          <small>{{ item.modo === 'gerado' ? 'Fontes da resposta' : 'Trechos da base de suporte' }}</small>
          <details v-for="fonte in item.fontes" :key="fonte.id" class="fonte-item">
            <summary>{{ fonte.titulo }} · {{ fonte.secao }}</summary>
            <p class="fonte-trecho">{{ fonte.trecho }}</p>
          </details>
        </div>

        <time class="bolha-hora">{{ item.horario }}</time>
      </div>
    </article>

    <div v-if="digitando" class="bolha-linha bolha-assistente">
      <div class="bolha bolha-digitando" role="status">Buscando orientação…</div>
    </div>
  </div>
</template>

<style scoped>
.chat-lista {
  flex: 1;
  overflow-y: auto;
  padding: 0.85rem;
  display: flex;
  flex-direction: column;
  gap: 0.7rem;
}

.bolha-linha {
  display: flex;
}

.bolha-usuario {
  justify-content: flex-end;
}

.bolha-assistente {
  justify-content: flex-start;
}

.bolha {
  max-width: 88%;
  padding: 0.65rem 0.85rem;
  border-radius: 0.9rem;
  border: 1px solid var(--border-subtle);
  background-color: var(--bg-subtle);
  color: var(--text-primary);
  display: grid;
  gap: 0.45rem;
  overflow-wrap: anywhere;
}

.bolha-usuario .bolha {
  background-color: var(--accent);
  color: var(--accent-text);
  border-color: transparent;
  border-bottom-right-radius: 0.25rem;
}

.bolha-assistente .bolha {
  border-bottom-left-radius: 0.25rem;
}

.bolha-texto {
  margin: 0;
  white-space: pre-wrap;
  font-size: 0.92rem;
  line-height: 1.42;
}

.bolha-acoes {
  display: flex;
  flex-wrap: wrap;
  gap: 0.35rem;
}

.bolha-fontes {
  display: grid;
  gap: 0.35rem;
}

.fonte-item {
  border: 1px solid var(--border-subtle);
  border-radius: var(--radius-sm);
  padding: 0.35rem 0.55rem;
  background-color: var(--bg-surface);
  color: var(--text-primary);
  font-size: 0.83rem;
}

.fonte-item summary {
  min-height: 44px;
  display: flex;
  align-items: center;
  font-weight: 600;
  cursor: pointer;
}

.fonte-trecho {
  margin: 0.35rem 0 0;
  white-space: pre-wrap;
  color: var(--text-secondary);
}

.bolha-hora {
  font-size: 0.72rem;
  opacity: 0.78;
  justify-self: end;
}

.bolha-digitando {
  color: var(--text-secondary);
  font-size: 0.88rem;
}
</style>
