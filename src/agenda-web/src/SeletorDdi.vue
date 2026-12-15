<script setup lang="ts">
import { computed, nextTick, ref, watch } from 'vue'
import Button from 'primevue/button'
import Dialog from 'primevue/dialog'
import Popover from 'primevue/popover'
import InputText from 'primevue/inputtext'
import type { CountryCode } from 'libphonenumber-js'
import { paises } from './telefone'

const props = defineProps<{ pais: CountryCode; desabilitado?: boolean; embutido?: boolean }>()
const emitir = defineEmits<{ selecionar: [CountryCode] }>()
const aberto = ref(false)
const expansao = ref(false)
const movel = ref(false)
const noFormulario = computed(() => props.embutido && !movel.value)
const busca = ref('')
const ordem = ref<'nome' | 'ddi'>('nome')
const popover = ref<InstanceType<typeof Popover> | null>(null)
const disparador = ref<HTMLElement | null>(null)
const painel = ref<HTMLElement | null>(null)
const atual = computed(() => paises.find(pais => pais.iso === props.pais)!)
const normalizar = (valor: string) => valor.normalize('NFD').replace(/\p{Diacritic}/gu, '').toLowerCase()
const lista = computed(() => {
  const termo = normalizar(busca.value.trim())
  const itens = /^\+?\d+$/.test(termo)
    ? paises.filter(pais => pais.ddi.startsWith(termo.replace('+', '')))
    : paises.filter(pais => normalizar(pais.nome).includes(termo))
  return ordem.value === 'ddi' ? [...itens].sort((a, b) => Number(a.ddi) - Number(b.ddi)) : itens
})

watch(busca, texto => {
  const ddi = texto.trim()
  if (!/^\+?\d+$/.test(ddi)) return
  const exatos = paises.filter(pais => pais.ddi === ddi.replace('+', ''))
  if (exatos.length === 1) emitir('selecionar', exatos[0]!.iso)
})

async function abrir(evento: MouseEvent) {
  if (noFormulario.value && expansao.value) {
    fechar()
    return
  }
  disparador.value = evento.currentTarget as HTMLElement
  movel.value = window.matchMedia('(max-width: 640px)').matches
  busca.value = ''
  ordem.value = 'nome'
  expansao.value = true
  if (noFormulario.value) focarBusca()
  else if (movel.value) aberto.value = true
  else {
    await nextTick()
    popover.value?.show(evento, disparador.value)
  }
}

function fechar() {
  expansao.value = false
  disparador.value?.focus()
}

function escolher(pais: CountryCode) {
  emitir('selecionar', pais)
  fecharPainel()
}

function fecharPainel() {
  if (noFormulario.value) fechar()
  else if (movel.value) aberto.value = false
  else popover.value?.hide()
}

function tratarTecla(evento: KeyboardEvent) {
  if (evento.key !== 'Escape' || evento.isComposing) return
  evento.preventDefault()
  evento.stopPropagation()
  fecharPainel()
}

function focarBusca() {
  void nextTick(() => painel.value?.querySelector('input')?.focus())
}
</script>

<template>
  <Button type="button" severity="secondary" outlined :disabled="desabilitado"
    :aria-label="'Selecionar DDI. Atual: ' + atual.nome + ', mais ' + atual.ddi"
    :aria-haspopup="noFormulario ? undefined : 'dialog'" :aria-expanded="expansao" @click="abrir">
    <span aria-hidden="true">{{ atual.bandeira }}</span> +{{ atual.ddi }}
  </Button>
  <component v-if="!noFormulario || expansao"
    :is="noFormulario ? 'section' : movel ? Dialog : Popover"
    :ref="el => { if (!movel && !noFormulario) popover = el as typeof popover }"
    v-bind="noFormulario ? { class: 'seletor-ddi-embutido', 'aria-label': 'País e DDI', onKeydown: tratarTecla }
      : movel ? { visible: aberto, modal: true, position: 'bottom', header: 'País e DDI', class: 'painel-ddi-movel' }
      : { 'aria-label': 'País e DDI' }" :pt="{ root: { onKeydown: tratarTecla } }"
    @update:visible="(valor: boolean) => { aberto = valor }" @show="focarBusca" @hide="fechar">
    <div ref="painel" class="painel-ddi">
      <InputText v-model="busca" type="search" placeholder="País ou DDI" aria-label="Buscar país ou DDI" />
      <label class="ordem-ddi">Ordenar por
        <select v-model="ordem"><option value="nome">País</option><option value="ddi">DDI</option></select>
      </label>
      <p v-if="!lista.length" role="status">Nenhum país encontrado.</p>
      <ul v-else class="lista-ddi">
        <li v-for="item in lista" :key="item.iso">
          <button type="button" :aria-pressed="item.iso === pais" @click="escolher(item.iso)">
            <span aria-hidden="true">{{ item.bandeira }}</span><span>{{ item.nome }}</span><strong>+{{ item.ddi }}</strong>
          </button>
        </li>
      </ul>
    </div>
  </component>
</template>
