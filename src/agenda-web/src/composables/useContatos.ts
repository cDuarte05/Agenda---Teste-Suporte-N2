import { nextTick, ref, watch } from 'vue'
import { ErroDaApi, solicitar, type Contato, type DadosContato, type Pagina } from '../services/api'
import { useDebounce } from './useDebounce'

export function useContatos(aoExpirarSessao: () => void) {
  const pagina = ref<Pagina>({ itens: [], pagina: 1, tamanho: 10, total: 0 })
  const busca = ref('')
  const termoAplicado = ref('')
  const buscaComDebounce = useDebounce(busca, 250)
  const carregando = ref(false)
  const mensagem = ref('')
  const aviso = ref('')
  const formulario = ref(false)
  const selecionado = ref<Contato | null>(null)
  const exclusao = ref<Contato | null>(null)
  const ocupado = ref(false)
  const falhaNoDialogo = ref('')
  const diagnostico = ref('')
  const erros = ref<Record<string, string[]>>({})
  const avatarPendente = ref<File | null>()

  watch(buscaComDebounce, novoTermo => {
    const normalizado = novoTermo.trim()
    if (normalizado === termoAplicado.value) return
    termoAplicado.value = normalizado
    void carregar(1)
  })

  async function carregar(numero = 1): Promise<boolean> {
    carregando.value = true
    mensagem.value = ''
    const consulta = new URLSearchParams({
      busca: termoAplicado.value,
      pagina: String(numero),
      tamanho: '10',
    })
    try {
      pagina.value = await solicitar<Pagina>('/api/contatos?' + consulta)
      return true
    } catch (falha) {
      if (falha instanceof ErroDaApi && falha.status === 401) {
        aoExpirarSessao()
      } else {
        mensagem.value = 'Não foi possível carregar os contatos.'
      }
      return false
    } finally {
      carregando.value = false
    }
  }

  function aplicarBuscaImediata() {
    termoAplicado.value = busca.value.trim()
    void carregar(1)
  }

  function limparBusca() {
    busca.value = ''
    if (termoAplicado.value) {
      termoAplicado.value = ''
      void carregar(1)
    }
  }

  function abrirFormulario(contato: Contato | null) {
    selecionado.value = contato
    avatarPendente.value = undefined
    erros.value = {}
    falhaNoDialogo.value = ''
    diagnostico.value = ''
    formulario.value = true
  }

  function confirmarExclusao(contato: Contato) {
    falhaNoDialogo.value = ''
    diagnostico.value = ''
    exclusao.value = contato
  }

  function mostrarFalha(falha: unknown) {
    if (falha instanceof ErroDaApi) {
      if (falha.status === 401) {
        falhaNoDialogo.value =
          'Sua sessão expirou. Copie os dados que deseja preservar, feche a janela e entre novamente.'
        return
      }
      diagnostico.value = [falha.problema.codigo, falha.problema.traceId].filter(Boolean).join(' · ')
    }
    falhaNoDialogo.value = 'Não foi possível concluir a operação. Tente novamente.'
  }

  async function salvar(dados: DadosContato) {
    if (ocupado.value) return
    ocupado.value = true
    falhaNoDialogo.value = ''
    diagnostico.value = ''
    erros.value = {}
    const contato = selecionado.value
    try {
      const salvo = await solicitar<Contato>(
        contato ? '/api/contatos/' + contato.id : '/api/contatos',
        contato ? 'PUT' : 'POST',
        dados,
      )
      if (avatarPendente.value !== undefined) {
        try {
          const arquivo = avatarPendente.value
          const corpo = new FormData()
          if (arquivo) corpo.append('arquivo', arquivo)
          await solicitar(
            '/api/contatos/' + salvo.id + '/avatar',
            arquivo ? 'PUT' : 'DELETE',
            arquivo ? corpo : undefined,
          )
        } catch {
          selecionado.value = { ...salvo, avatarId: contato?.avatarId }
          falhaNoDialogo.value = 'Contato salvo. Não foi possível atualizar a foto. Tente salvar novamente.'
          await carregar(pagina.value.pagina)
          return
        }
      }
      formulario.value = false
      aviso.value = contato ? 'Contato atualizado.' : 'Contato cadastrado.'
      await carregar(contato ? pagina.value.pagina : 1)
    } catch (falha) {
      mostrarFalha(falha)
      if (falha instanceof ErroDaApi) {
        erros.value = falha.status === 409 ? { email: [falha.message] } : falha.problema.errors ?? {}
        if (Object.keys(erros.value).length) {
          falhaNoDialogo.value = ''
          ocupado.value = false
          await nextTick()
          document.getElementById(Object.keys(erros.value)[0]!)?.focus()
        }
      }
    } finally {
      ocupado.value = false
    }
  }

  async function excluir() {
    if (!exclusao.value || ocupado.value) return
    ocupado.value = true
    try {
      await solicitar('/api/contatos/' + exclusao.value.id, 'DELETE')
      exclusao.value = null
      aviso.value = 'Contato excluído.'
      await carregar(Math.max(1, pagina.value.pagina - (pagina.value.itens.length === 1 ? 1 : 0)))
    } catch (falha) {
      mostrarFalha(falha)
    } finally {
      ocupado.value = false
    }
  }

  function limparEstadoContatos() {
    pagina.value = { itens: [], pagina: 1, tamanho: 10, total: 0 }
    busca.value = ''
    termoAplicado.value = ''
    aviso.value = ''
    mensagem.value = ''
    formulario.value = false
    selecionado.value = null
    exclusao.value = null
  }

  return {
    pagina,
    busca,
    termoAplicado,
    carregando,
    mensagem,
    aviso,
    formulario,
    selecionado,
    exclusao,
    ocupado,
    falhaNoDialogo,
    diagnostico,
    erros,
    avatarPendente,
    carregar,
    aplicarBuscaImediata,
    limparBusca,
    abrirFormulario,
    confirmarExclusao,
    salvar,
    excluir,
    limparEstadoContatos,
  }
}
