<script setup lang="ts">
import { computed, nextTick, onMounted, onUnmounted, ref, watch } from 'vue'
import type { CountryCode } from 'libphonenumber-js'
import BaseButton from '../ui/BaseButton.vue'
import BaseModal from '../ui/BaseModal.vue'
import { paises } from '../../utils/telefone'

const props = defineProps<{
  pais: CountryCode
  desabilitado?: boolean
}>()

const emitir = defineEmits<{ selecionar: [CountryCode] }>()

const aberto = ref(false)
const movel = ref(false)
const busca = ref('')
const ordem = ref<'nome' | 'ddi'>('nome')
const container = ref<HTMLElement | null>(null)
const painel = ref<HTMLElement | null>(null)

const atual = computed(() => paises.find(p => p.iso === props.pais) ?? paises[0]!)
const normalizar = (valor: string) =>
  valor.normalize('NFD').replace(/\p{Diacritic}/gu, '').toLowerCase()

const lista = computed(() => {
  const termo = normalizar(busca.value.trim())
  const itens = /^\+?\d+$/.test(termo)
    ? paises.filter(p => p.ddi.startsWith(termo.replace('+', '')))
    : paises.filter(p => normalizar(p.nome).includes(termo))
  return ordem.value === 'ddi'
    ? [...itens].sort((a, b) => Number(a.ddi) - Number(b.ddi))
    : itens
})

watch(busca, texto => {
  const ddi = texto.trim()
  if (!/^\+?\d+$/.test(ddi)) return
  const exatos = paises.filter(p => p.ddi === ddi.replace('+', ''))
  if (exatos.length === 1) emitir('selecionar', exatos[0]!.iso)
})

async function abrir() {
  if (aberto.value) {
    fechar()
    return
  }
  movel.value = window.matchMedia('(max-width: 640px)').matches
  busca.value = ''
  ordem.value = 'nome'
  aberto.value = true
  if (!movel.value) await focarBusca()
}

function fechar() {
  aberto.value = false
  if (!movel.value) {
    void nextTick(() => container.value?.querySelector('button')?.focus())
  }
}

function escolher(pais: CountryCode) {
  emitir('selecionar', pais)
  fechar()
}

async function focarBusca() {
  await nextTick()
  painel.value?.querySelector<HTMLInputElement>('input')?.focus()
}

function aoClicarFora(evento: MouseEvent) {
  if (!aberto.value || movel.value) return
  if (container.value && !container.value.contains(evento.target as Node)) {
    aberto.value = false
  }
}

function tratarTeclaPopover(evento: KeyboardEvent) {
  if (evento.key !== 'Escape' || evento.isComposing) return
  evento.preventDefault()
  evento.stopPropagation()
  fechar()
}

onMounted(() => document.addEventListener('pointerdown', aoClicarFora))
onUnmounted(() => document.removeEventListener('pointerdown', aoClicarFora))
</script>

<template>
  <div ref="container" class="ddi-wrapper">
    <BaseButton
      variant="secondary"
      :disabled="desabilitado"
      :aria-label="'Selecionar DDI. Atual: ' + atual.nome + ', mais ' + atual.ddi"
      aria-haspopup="dialog"
      :aria-expanded="aberto"
      @click="abrir"
    >
      <span aria-hidden="true">{{ atual.bandeira }}</span>
      <span class="tabular">+{{ atual.ddi }}</span>
    </BaseButton>

    <BaseModal
      v-if="movel"
      v-model:visible="aberto"
      title="País e DDI"
      variant="sheet"
      @show="focarBusca"
    >
      <div ref="painel" class="painel-ddi">
        <input v-model="busca" type="search" placeholder="País ou DDI (ex: 55, 351)" aria-label="Buscar país ou DDI" />
        <label class="ordem-ddi">
          <span>Ordenar por</span>
          <select v-model="ordem">
            <option value="nome">País</option>
            <option value="ddi">DDI</option>
          </select>
        </label>
        <p v-if="!lista.length" role="status" class="estado-ddi">Nenhum país encontrado.</p>
        <ul v-else class="lista-ddi">
          <li v-for="item in lista" :key="item.iso">
            <button type="button" :aria-pressed="item.iso === pais" @click="escolher(item.iso)">
              <span aria-hidden="true">{{ item.bandeira }}</span>
              <span class="nome-pais">{{ item.nome }}</span>
              <strong class="tabular">+{{ item.ddi }}</strong>
            </button>
          </li>
        </ul>
      </div>
    </BaseModal>

    <div
      v-else-if="aberto"
      ref="painel"
      role="dialog"
      aria-label="País e DDI"
      class="popup-ddi painel"
      @keydown="tratarTeclaPopover"
    >
      <div class="painel-ddi">
        <input v-model="busca" type="search" placeholder="País ou DDI (ex: 55, 351)" aria-label="Buscar país ou DDI" />
        <label class="ordem-ddi">
          <span>Ordenar por</span>
          <select v-model="ordem">
            <option value="nome">País</option>
            <option value="ddi">DDI</option>
          </select>
        </label>
        <p v-if="!lista.length" role="status" class="estado-ddi">Nenhum país encontrado.</p>
        <ul v-else class="lista-ddi">
          <li v-for="item in lista" :key="item.iso">
            <button type="button" :aria-pressed="item.iso === pais" @click="escolher(item.iso)">
              <span aria-hidden="true">{{ item.bandeira }}</span>
              <span class="nome-pais">{{ item.nome }}</span>
              <strong class="tabular">+{{ item.ddi }}</strong>
            </button>
          </li>
        </ul>
      </div>
    </div>
  </div>
</template>

<style scoped>
.ddi-wrapper {
  position: relative;
}

.popup-ddi {
  position: absolute;
  top: calc(100% + 0.4rem);
  left: 0;
  z-index: 70;
  width: min(20rem, calc(100vw - 2rem));
  padding: 0.8rem;
  background-color: var(--bg-surface-elevated);
  border: 1px solid var(--border-subtle);
  box-shadow: var(--shadow-lg);
}

.painel-ddi {
  display: grid;
  gap: 0.6rem;
}

.ordem-ddi {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.5rem;
  font-size: 0.9rem;
  color: var(--text-secondary);
}

.ordem-ddi select {
  width: auto;
  min-width: 7rem;
}

.estado-ddi {
  margin: 0;
  padding: 0.75rem 0;
  text-align: center;
  color: var(--text-secondary);
}

.lista-ddi {
  list-style: none;
  margin: 0;
  padding: 0;
  overflow-y: auto;
  max-height: min(42dvh, 17rem);
  display: grid;
  gap: 0.2rem;
}

.lista-ddi button {
  display: grid;
  grid-template-columns: 1.65rem minmax(0, 1fr) auto;
  gap: 0.45rem;
  width: 100%;
  min-height: 44px;
  align-items: center;
  text-align: left;
  padding: 0.45rem 0.6rem;
  border: 0;
  border-radius: var(--radius-sm);
  background: transparent;
  color: var(--text-primary);
  cursor: pointer;
}

.lista-ddi button:hover,
.lista-ddi button[aria-pressed="true"] {
  background-color: var(--bg-selection);
  color: var(--text-selection);
}

.nome-pais {
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}
</style>
