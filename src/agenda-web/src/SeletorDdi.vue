<script setup lang="ts">
import { computed, nextTick, ref, watch } from 'vue'
import BaseButton from './components/ui/BaseButton.vue'
import BaseModal from './components/ui/BaseModal.vue'
import type { CountryCode } from 'libphonenumber-js'
import { paises } from './telefone'

const props = defineProps<{ pais: CountryCode; desabilitado?: boolean }>()
const emitir = defineEmits<{ selecionar: [CountryCode] }>()
const aberto = ref(false)
const movel = ref(false)
const busca = ref('')
const ordem = ref<'nome' | 'ddi'>('nome')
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

function abrir() {
  movel.value = window.matchMedia('(max-width: 640px)').matches
  busca.value = ''
  ordem.value = 'nome'
  aberto.value = true
}

function escolher(pais: CountryCode) {
  emitir('selecionar', pais)
  aberto.value = false
}

function focarBusca() {
  void nextTick(() => painel.value?.querySelector('input')?.focus())
}
</script>

<template>
  <BaseButton
    variant="secondary"
    :disabled="desabilitado"
    :aria-label="'Selecionar DDI. Atual: ' + atual.nome + ', mais ' + atual.ddi"
    aria-haspopup="dialog"
    :aria-expanded="aberto"
    @click="abrir"
  >
    <span aria-hidden="true">{{ atual.bandeira }}</span> +{{ atual.ddi }}
  </BaseButton>
  <BaseModal
    v-model:visible="aberto"
    title="País e DDI"
    :variant="movel ? 'sheet' : 'dialog'"
    @show="focarBusca"
  >
    <div ref="painel" class="painel-ddi">
      <input v-model="busca" type="search" placeholder="País ou DDI" aria-label="Buscar país ou DDI" />
      <label class="ordem-ddi">
        Ordenar por
        <select v-model="ordem">
          <option value="nome">País</option>
          <option value="ddi">DDI</option>
        </select>
      </label>
      <p v-if="!lista.length" role="status">Nenhum país encontrado.</p>
      <ul v-else class="lista-ddi">
        <li v-for="item in lista" :key="item.iso">
          <button type="button" :aria-pressed="item.iso === pais" @click="escolher(item.iso)">
            <span aria-hidden="true">{{ item.bandeira }}</span>
            <span>{{ item.nome }}</span>
            <strong>+{{ item.ddi }}</strong>
          </button>
        </li>
      </ul>
    </div>
  </BaseModal>
</template>
