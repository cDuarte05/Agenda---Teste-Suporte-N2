<script setup lang="ts">
import AvatarBadge from '../ui/AvatarBadge.vue'
import BaseButton from '../ui/BaseButton.vue'
import type { Contato } from '../../services/api'
import { exibirTelefone } from '../../utils/telefone'

defineProps<{ contatos: Contato[] }>()
const emitir = defineEmits<{ editar: [Contato]; excluir: [Contato] }>()
</script>

<template>
  <ul class="lista" aria-label="Contatos">
    <li v-for="contato in contatos" :key="contato.id" class="contato">
      <AvatarBadge :nome="contato.nome" :avatar-id="contato.avatarId" tamanho="md" />
      <div class="identificacao">
        <strong>{{ contato.nome }}</strong>
        <a :href="'mailto:' + contato.email">{{ contato.email }}</a>
      </div>
      <a class="telefone tabular" :href="'tel:' + contato.telefone">
        {{ exibirTelefone(contato.telefone, contato.paisTelefone) }}
      </a>
      <div class="acoes-item">
        <BaseButton variant="ghost" size="sm" :aria-label="'Editar ' + contato.nome" @click="emitir('editar', contato)">
          Editar
        </BaseButton>
        <BaseButton variant="ghost" size="sm" :aria-label="'Excluir ' + contato.nome" @click="emitir('excluir', contato)">
          Excluir
        </BaseButton>
      </div>
    </li>
  </ul>
</template>

<style scoped>
.lista {
  list-style: none;
  padding: 0;
  margin: 0;
}

.contato {
  display: grid;
  grid-template-columns: 2.75rem minmax(0, 1fr);
  gap: 0.55rem 0.8rem;
  align-items: center;
  padding: 0.95rem 1rem;
  border-top: 1px solid var(--border-subtle);
}

.identificacao {
  display: grid;
  gap: 0.2rem;
  min-width: 0;
  overflow-wrap: anywhere;
}

.telefone,
.acoes-item {
  grid-column: 2;
}

.contato a {
  display: inline-flex;
  align-items: center;
  min-height: 44px;
  overflow-wrap: anywhere;
}

.acoes-item {
  display: flex;
  flex-wrap: wrap;
  gap: 0.45rem;
}

@media (min-width: 641px) {
  .contato {
    grid-template-columns: 2.75rem minmax(0, 1fr) minmax(9.5rem, auto) auto;
    gap: 1rem;
  }

  .telefone,
  .acoes-item {
    grid-column: auto;
  }

  .acoes-item {
    justify-content: flex-end;
  }
}
</style>
