import { computed, ref, watchEffect } from 'vue'
import { solicitar, type Preferencias } from '../services/api'

const preferenciasPadrao: Preferencias = {
  tema: 'claro',
  papelDeParede: 'padrao',
  papelDeParedeId: null,
}

export function useTema() {
  const preferencias = ref<Preferencias>({ ...preferenciasPadrao })
  const ehEscuro = computed(() => preferencias.value.tema === 'escuro')

  watchEffect(() => {
    if (typeof document === 'undefined') return
    const raiz = document.documentElement
    const escuro = ehEscuro.value
    raiz.classList.toggle('tema-escuro', escuro)
    raiz.classList.toggle('agenda-escura', escuro)
    raiz.style.colorScheme = escuro ? 'dark' : 'light'
  })

  function aplicarPreferencias(dados: Preferencias) {
    preferencias.value = { ...dados }
  }

  function limparPreferencias() {
    preferencias.value = { ...preferenciasPadrao }
  }

  async function carregarPreferencias(): Promise<Preferencias | null> {
    const dados = await solicitar<Preferencias>('/api/perfil/preferencias')
    preferencias.value = dados
    return dados
  }

  async function alternarTemaRapido() {
    const proximoTema = ehEscuro.value ? 'claro' : 'escuro'
    const anterior = { ...preferencias.value }
    preferencias.value = { ...preferencias.value, tema: proximoTema }
    try {
      await solicitar('/api/perfil/preferencias', 'PUT', {
        tema: proximoTema,
        papelDeParede: preferencias.value.papelDeParede,
      })
    } catch {
      preferencias.value = anterior
    }
  }

  return {
    preferencias,
    ehEscuro,
    aplicarPreferencias,
    limparPreferencias,
    carregarPreferencias,
    alternarTemaRapido,
  }
}
