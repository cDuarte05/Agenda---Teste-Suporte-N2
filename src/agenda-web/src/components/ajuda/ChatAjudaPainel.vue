<script setup lang="ts">
import { nextTick, onMounted, ref, watch } from 'vue'
import ChatAjudaCabecalho from './ChatAjudaCabecalho.vue'
import ChatAjudaEntrada from './ChatAjudaEntrada.vue'
import ChatAjudaMensagens, { type AcaoAssistidaChat, type MensagemChat } from './ChatAjudaMensagens.vue'
import ChatAjudaSugestoes, { type ContextoTela } from './ChatAjudaSugestoes.vue'
import { ErroDaApi, solicitar, type DadosContato, type ResultadoDeAjuda } from '../../services/api'

const props = defineProps<{
  conectado: boolean
  contexto: ContextoTela
}>()

const emitir = defineEmits<{
  fechar: []
  rascunho: [DadosContato]
  buscar: [string]
  acao: [AcaoAssistidaChat['id']]
}>()

const horaAtual = () =>
  new Date().toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' })

function mensagemInicial(): MensagemChat {
  return {
    id: 'boas-vindas',
    autor: 'assistente',
    texto: 'Olá! Como posso ajudar você na Agenda telefônica hoje? Escolha uma sugestão rápida ou envie sua pergunta.',
    horario: horaAtual(),
  }
}

const mensagens = ref<MensagemChat[]>([mensagemInicial()])
const ocupado = ref(false)
const corpoRef = ref<HTMLElement | null>(null)

onMounted(() => corpoRef.value?.querySelector('textarea')?.focus())

function limpar() {
  mensagens.value = [mensagemInicial()]
}

// Higieniza e-mails, telefones longos ou tokens antes de consultar a API N2 para evitar falsos bloqueios.
function sanitizarParaConsulta(texto: string) {
  return texto
    .replace(/[\w.!#$%&'*+/=?^`{|}~-]+@[\w-]+(?:\.[\w-]+)+/g, 'email')
    .replace(/\+?\d[\d\s().-]{6,}\d/g, 'telefone')
    .replace(/\b(?:bearer|api[_ -]?key|token|senha)\s*[:=]\s*\S+/gi, 'credencial')
    .trim()
}

function sugerirAcoes(texto: string): AcaoAssistidaChat[] {
  const normal = texto.toLowerCase()
  const acoes: AcaoAssistidaChat[] = []
  if (!props.conectado && (normal.includes('senha') || normal.includes('esqueci'))) {
    acoes.push({ id: 'recuperar-senha', rotulo: 'Abrir recuperação de senha' })
  }
  if (props.conectado && (normal.includes('frase') || normal.includes('contato') || normal.includes('ddi'))) {
    acoes.push({ id: 'novo-contato', rotulo: 'Abrir Novo contato' })
  }
  if (props.conectado && (normal.includes('tema') || normal.includes('escuro') || normal.includes('papel') || normal.includes('perfil') || normal.includes('foto'))) {
    acoes.push({ id: 'perfil', rotulo: 'Ir para Meu Perfil' })
    if (normal.includes('tema') || normal.includes('escuro')) {
      acoes.push({ id: 'alternar-tema', rotulo: 'Alternar claro/escuro' })
    }
  }
  return acoes
}

function respostaLocalRapida(texto: string): string {
  const normal = texto.toLowerCase()
  if (normal.includes('frase')) {
    return 'No chat, escreva nome, e-mail e telefone em linguagem natural (ex.: "Adicione Maria com número (19) 99999-9999 e e-mail maria@example.com"). Os campos serão preenchidos para você revisar antes de salvar.'
  }
  if (normal.includes('ddi') || normal.includes('telefone') || normal.includes('máscara')) {
    return 'Clique no seletor de bandeira (+55) ao lado do telefone para digitar o código DDI ou rolar a lista de países. A máscara é aplicada automaticamente na digitação e na exibição dos contatos.'
  }
  if (normal.includes('tema') || normal.includes('papel') || normal.includes('escuro')) {
    return 'Você pode alternar entre Claro e Escuro direto no topo da tela ou abrir "Meu Perfil → Aparência" para escolher papéis de parede predefinidos ou enviar uma imagem própria.'
  }
  if (normal.includes('foto') || normal.includes('compress') || normal.includes('avatar')) {
    return 'Fotos de perfil e de contatos são otimizadas automaticamente no navegador (até 256×256 px, ~50 KB). Papéis de parede personalizados são otimizados para até 1280 px (~150 KB).'
  }
  if (normal.includes('senha') || normal.includes('esqueci')) {
    return 'Na tela de acesso, clique em "Esqueci minha senha" para receber um link de redefinição por e-mail. Se já estiver conectado, altere sua senha em "Meu Perfil → Segurança".'
  }
  if (normal.includes('duplicad') || normal.includes('já cadastrado') || normal.includes('409')) {
    return 'Cada agenda aceita apenas um contato por endereço de e-mail. Verifique na busca se o contato já existe e use "Editar" para atualizar telefone ou nome.'
  }
  return 'Use a busca rápida no topo da lista para localizar contatos por nome, e-mail ou telefone, ou clique em "Novo contato" para adicionar um registro com DDI.'
}

async function enviar(perguntaOriginal: string) {
  if (ocupado.value) return
  mensagens.value.push({
    id: `u-${Date.now()}`,
    autor: 'usuario',
    texto: perguntaOriginal,
    horario: horaAtual(),
  })

  const acoes = sugerirAcoes(perguntaOriginal)

  if (!props.conectado) {
    mensagens.value.push({
      id: `a-${Date.now()}`,
      autor: 'assistente',
      texto: respostaLocalRapida(perguntaOriginal),
      horario: horaAtual(),
      acoes,
    })
    return
  }

  const busca = perguntaOriginal.match(/^(?:busque|buscar|procure|procurar|encontre|pesquise|localize)\s+(?:(?:o\s+)?contato\s+)?(.+)$/i)
  if (busca?.[1]) {
    emitir('buscar', busca[1].trim().slice(0, 120))
    return
  }

  ocupado.value = true
  try {
    if (/^(?:adicione|adicionar|cadastre|cadastrar|crie|criar|registre|registrar)\s+/i.test(perguntaOriginal)) {
      const rascunho = await solicitar<DadosContato>('/api/contatos/rascunhos', 'POST', { frase: perguntaOriginal })
      emitir('rascunho', rascunho)
      return
    }

    const consultaLimpa = sanitizarParaConsulta(perguntaOriginal)
    const retorno = await solicitar<ResultadoDeAjuda>('/api/ajuda/consultas', 'POST', {
      pergunta: consultaLimpa.length >= 3 ? consultaLimpa : 'ajuda agenda contatos',
    })
    const textoResposta =
      retorno.modo === 'sem-fontes' ? respostaLocalRapida(perguntaOriginal) : retorno.resposta
    mensagens.value.push({
      id: `a-${Date.now()}`,
      autor: 'assistente',
      texto: textoResposta,
      horario: horaAtual(),
      fontes: retorno.fontes,
      acoes,
    })
  } catch (falha) {
    const textoErro =
      falha instanceof ErroDaApi && falha.status === 429
        ? 'Muitas consultas em sequência. Aguarde alguns instantes e tente novamente.'
        : falha instanceof ErroDaApi && falha.status === 400 ? falha.message
          : respostaLocalRapida(perguntaOriginal)
    mensagens.value.push({
      id: `a-${Date.now()}`,
      autor: 'assistente',
      texto: textoErro,
      horario: horaAtual(),
      acoes,
    })
  } finally {
    ocupado.value = false
  }
}

watch(
  () => mensagens.value.length,
  async () => {
    await nextTick()
    const lista = corpoRef.value?.querySelector('.chat-lista')
    if (lista) lista.scrollTop = lista.scrollHeight
  },
)
</script>

<template>
  <section ref="corpoRef" class="chat-painel painel" role="dialog" aria-label="Chat de ajuda da agenda" @keydown.esc.stop="emitir('fechar')">
    <ChatAjudaCabecalho :tem-mensagens="mensagens.length > 1" @limpar="limpar" @fechar="emitir('fechar')" />
    <ChatAjudaMensagens
      :mensagens="mensagens"
      :digitando="ocupado"
      @executar-acao="id => emitir('acao', id)"
    />
    <ChatAjudaSugestoes :contexto="contexto" :desabilitado="ocupado" @selecionar="enviar" />
    <ChatAjudaEntrada :ocupado="ocupado" @enviar="enviar" />
  </section>
</template>

<style scoped>
.chat-painel {
  width: min(24rem, calc(100vw - 1.5rem));
  height: min(32rem, calc(100dvh - 7.5rem));
  display: flex;
  flex-direction: column;
  overflow: hidden;
  background-color: var(--bg-surface);
  border: 1px solid var(--border-subtle);
  box-shadow: var(--shadow-lg);
}
</style>
