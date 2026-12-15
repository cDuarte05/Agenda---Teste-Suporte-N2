<script setup lang="ts">
import { computed, nextTick, ref, watch } from 'vue'
import Button from 'primevue/button'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import Popover from 'primevue/popover'
import Select from 'primevue/select'
import type { CountryCode } from 'libphonenumber-js'
import { paises } from '../../utils/telefone'

const props = defineProps<{
  pais: CountryCode
  desabilitado?: boolean
}>()

const emitir = defineEmits<{ selecionar: [CountryCode] }>()

const aberto = ref(false)
const expansao = ref(false)
const movel = ref(false)
const busca = ref('')
const ordem = ref<'nome' | 'ddi'>('nome')
const popover = ref<InstanceType<typeof Popover> | null>(null)
const disparador = ref<HTMLElement | null>(null)
const painel = ref<HTMLElement | null>(null)

const opcoesOrdem = [
  { value: 'nome', label: 'País' },
  { value: 'ddi', label: 'DDI' },
]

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

async function abrir(evento: MouseEvent) {
  if (expansao.value) {
    fecharPainel()
    return
  }
  disparador.value = evento.currentTarget as HTMLElement
  movel.value = window.matchMedia('(max-width: 640px)').matches
  busca.value = ''
  ordem.value = 'nome'
  expansao.value = true
  if (movel.value) {
    aberto.value = true
  } else {
    await nextTick()
    popover.value?.show(evento, disparador.value)
  }
}

function aoFechar() {
  expansao.value = false
  disparador.value?.focus()
}

function escolher(pais: CountryCode) {
  emitir('selecionar', pais)
  fecharPainel()
}

function fecharPainel() {
  expansao.value = false
  if (movel.value) aberto.value = false
  else popover.value?.hide()
  disparador.value?.focus()
}

function tratarTecla(evento: KeyboardEvent) {
  if (evento.key !== 'Escape' || evento.isComposing) return
  evento.preventDefault()
  evento.stopPropagation()
  fecharPainel()
}

function focarBusca() {
  void nextTick(() => painel.value?.querySelector<HTMLInputElement>('input')?.focus())
}
</script>

<template>
  <Button
    type="button"
    severity="secondary"
    outlined
    :disabled="desabilitado"
    :aria-label="'Selecionar DDI. Atual: ' + atual.nome + ', mais ' + atual.ddi"
    aria-haspopup="dialog"
    :aria-expanded="expansao"
    @click="abrir"
  >
    <span aria-hidden="true">{{ atual.bandeira }}</span>
    <span class="tabular">+{{ atual.ddi }}</span>
  </Button>

  <Dialog
    v-if="movel"
    v-model:visible="aberto"
    modal
    position="bottom"
    header="País e DDI"
    class="dialogo-sheet"
    :pt="{ root: { onKeydown: tratarTecla } }"
    @show="focarBusca"
    @hide="aoFechar"
  >
    <div ref="painel" class="painel-ddi">
      <InputText v-model="busca" type="search" fluid placeholder="País ou DDI (ex: 55, 351)" aria-label="Buscar país ou DDI" />
      <div class="ordem-ddi">
        <label for="ordem-ddi-movel">Ordenar por</label>
        <Select
          input-id="ordem-ddi-movel" aria-label="Ordenar por"
          v-model="ordem"
          :options="opcoesOrdem"
          option-label="label"
          option-value="value"
        />
      </div>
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
  </Dialog>

  <Popover
    v-else
    ref="popover"
    class="popup-ddi"
    aria-label="País e DDI"
    :pt="{ root: { onKeydown: tratarTecla } }"
    @show="focarBusca"
    @hide="aoFechar"
  >
    <div ref="painel" class="painel-ddi">
      <InputText v-model="busca" type="search" fluid placeholder="País ou DDI (ex: 55, 351)" aria-label="Buscar país ou DDI" />
      <div class="ordem-ddi">
        <label for="ordem-ddi-desk">Ordenar por</label>
        <Select
          input-id="ordem-ddi-desk" aria-label="Ordenar por"
          v-model="ordem"
          :options="opcoesOrdem"
          option-label="label"
          option-value="value"
        />
      </div>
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
  </Popover>
</template>

<style scoped>
.painel-ddi {
  display: grid;
  gap: 0.6rem;
  width: min(19rem, 100%);
}

.ordem-ddi {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.5rem;
  font-size: 0.9rem;
  color: var(--text-secondary);
}

.ordem-ddi :deep(.p-select) {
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
  max-height: min(36dvh, 16rem);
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
