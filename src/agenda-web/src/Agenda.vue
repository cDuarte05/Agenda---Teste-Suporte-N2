<script setup lang="ts">
import { computed, defineAsyncComponent, onMounted, ref } from 'vue'
import ChatAjudaFlutuante from './components/ajuda/ChatAjudaFlutuante.vue'
import type { AcaoAssistidaChat } from './components/ajuda/ChatAjudaMensagens.vue'
import type { ContextoTela } from './components/ajuda/ChatAjudaSugestoes.vue'
import AcessoDaAgenda from './components/auth/AcessoDaAgenda.vue'
import CadastroDaAgenda from './components/auth/CadastroDaAgenda.vue'
import BarraDeBuscaContatos from './components/contatos/BarraDeBuscaContatos.vue'
import ListaDeContatos from './components/contatos/ListaDeContatos.vue'
import CabecalhoDaAplicacao from './components/layout/CabecalhoDaAplicacao.vue'
import NavegacaoPrincipal from './components/layout/NavegacaoPrincipal.vue'
import BaseAlert from './components/ui/BaseAlert.vue'
import BaseButton from './components/ui/BaseButton.vue'
import BaseModal from './components/ui/BaseModal.vue'
import { useContatos } from './composables/useContatos'
import { useTema } from './composables/useTema'
import { solicitar, type Contato, type DadosContato } from './services/api'
import { urlDaMidia } from './utils/imagens'

const FormularioDeContato = defineAsyncComponent(
  () => import('./components/contatos/FormularioDeContato.vue'),
)
const ModalExclusaoContato = defineAsyncComponent(
  () => import('./components/contatos/ModalExclusaoContato.vue'),
)
const MeuPerfil = defineAsyncComponent(() => import('./components/perfil/MeuPerfil.vue'))
const RecuperarSenha = defineAsyncComponent(() => import('./components/auth/RecuperarSenha.vue'))

const endereco = new URL(window.location.href)
const verificarCadastro = endereco.searchParams.get('cadastro') === 'verificar'
const recuperarSenha = endereco.pathname === '/reset-password' || endereco.searchParams.get('recuperar') === 'redefinir'
const tokenDaUrl = new URLSearchParams(endereco.hash.slice(1)).get('token') ?? undefined
const tokenDoCadastro = ref(verificarCadastro ? tokenDaUrl : undefined)
const tokenDaRecuperacao = ref(recuperarSenha ? endereco.searchParams.get('token') ?? tokenDaUrl : undefined)
if (verificarCadastro || recuperarSenha) {
  window.history.replaceState(null, '', recuperarSenha ? '/' : endereco.pathname)
}

const emailCadastrado = ref('')
const avisoAcesso = ref('')
const estado = ref<'iniciando' | 'acesso' | 'agenda' | 'cadastro' | 'recuperar'>(
  verificarCadastro ? 'cadastro' : recuperarSenha ? 'recuperar' : 'iniciando',
)
const aba = ref<'contatos' | 'perfil'>('contatos')
let geracaoSessao = 0

const contextoChat = computed<ContextoTela>(() => {
  if (estado.value === 'cadastro') return 'cadastro'
  if (estado.value === 'recuperar') return 'recuperar'
  if (estado.value === 'agenda') return aba.value === 'perfil' ? 'perfil' : 'contatos'
  return 'acesso'
})

const {
  preferencias,
  ehEscuro,
  limparPreferencias,
  carregarPreferencias: buscarPreferencias,
  alternarTemaRapido,
} = useTema()

const {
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
  carregar: carregarLista,
  aplicarBuscaImediata,
  limparBusca,
  abrirFormulario: abrirFormularioBase,
  confirmarExclusao,
  salvar,
  excluir,
  limparEstadoContatos,
} = useContatos(limparSessao)

const rascunhoChat = ref<DadosContato | null>(null)

function abrirFormulario(contato: Contato | null, rascunho: DadosContato | null = null) {
  rascunhoChat.value = rascunho
  abrirFormularioBase(contato)
}

function revisarRascunho(dados: DadosContato) {
  if (estado.value !== 'agenda') return
  aba.value = 'contatos'
  abrirFormulario(null, dados)
}

function buscarPeloChat(termo: string) {
  if (estado.value !== 'agenda') return
  aba.value = 'contatos'
  busca.value = termo
  aplicarBuscaImediata()
}

async function carregarPreferencias() {
  const geracao = geracaoSessao
  try {
    const dados = await buscarPreferencias()
    if (estado.value !== 'agenda' || geracao !== geracaoSessao || !dados) {
      return
    }
  } catch {
    /* Mantém tema atual quando as preferências falharem temporariamente. */
  }
}

async function carregar(numero = 1) {
  const sucesso = await carregarLista(numero)
  if (!sucesso) return
  const abriuSessao = estado.value !== 'agenda'
  estado.value = 'agenda'
  if (abriuSessao) void carregarPreferencias()
}

async function sair() {
  mensagem.value = ''
  try {
    await solicitar('/api/sessao/sair', 'POST')
    limparSessao()
  } catch {
    mensagem.value = 'Não foi possível encerrar a sessão. Tente novamente.'
  }
}

function limparSessao() {
  geracaoSessao++
  rascunhoChat.value = null
  limparEstadoContatos()
  limparPreferencias()
  aba.value = 'contatos'
  avisoAcesso.value = ''
  estado.value = 'acesso'
}

function voltarParaAcesso(email = '') {
  tokenDoCadastro.value = undefined
  tokenDaRecuperacao.value = undefined
  emailCadastrado.value = email
  avisoAcesso.value = ''
  estado.value = 'acesso'
}

function concluiuRecuperacao() {
  tokenDaRecuperacao.value = undefined
  emailCadastrado.value = ''
  avisoAcesso.value = 'Senha redefinida com sucesso. Entre com a nova senha.'
  estado.value = 'acesso'
}

function executarAcaoChat(acao: AcaoAssistidaChat['id']) {
  if (acao === 'recuperar-senha' && estado.value !== 'agenda') {
    estado.value = 'recuperar'
    return
  }
  if (estado.value !== 'agenda') return
  if (acao === 'novo-contato') {
    aba.value = 'contatos'
    abrirFormulario(null)
  } else if (acao === 'perfil') {
    aba.value = 'perfil'
  } else if (acao === 'alternar-tema') {
    void alternarTemaRapido()
  }
}

onMounted(() => {
  if (!verificarCadastro && !recuperarSenha) void carregar()
})
</script>

<template>
  <div
    class="aplicacao"
    :class="['tema-' + preferencias.tema, 'fundo-' + preferencias.papelDeParede]"
    :style="
      preferencias.papelDeParede === 'personalizado' && preferencias.papelDeParedeId
        ? { '--papel': 'url(' + urlDaMidia(preferencias.papelDeParedeId) + ')' }
        : undefined
    "
  >
    <CabecalhoDaAplicacao
      :conectado="estado === 'agenda'"
      :eh-escuro="ehEscuro"
      @sair="sair"
      @alternar-tema="alternarTemaRapido"
    />

    <div :class="{ 'layout-agenda': estado === 'agenda' }" class="largura">
      <NavegacaoPrincipal
        v-if="estado === 'agenda'"
        :aba="aba"
        @selecionar="nova => (aba = nova)"
      />

      <main>
        <BaseAlert v-if="estado === 'acesso' && avisoAcesso" severity="info" class="banner-acesso">
          {{ avisoAcesso }}
        </BaseAlert>

        <AcessoDaAgenda
          v-if="estado === 'acesso'"
          :email-inicial="emailCadastrado"
          @entrou="carregar()"
          @cadastrar="estado = 'cadastro'"
          @recuperar="estado = 'recuperar'"
        />

        <CadastroDaAgenda
          v-else-if="estado === 'cadastro'"
          :token-inicial="tokenDoCadastro"
          @voltar="voltarParaAcesso()"
          @concluiu="voltarParaAcesso"
        />

        <RecuperarSenha
          v-else-if="estado === 'recuperar'"
          :token-inicial="tokenDaRecuperacao"
          @voltar="voltarParaAcesso()"
          @concluiu="concluiuRecuperacao"
        />

        <p v-else-if="estado === 'iniciando' && carregando" role="status">Carregando agenda…</p>

        <BaseAlert v-if="mensagem" severity="error">
          <span>{{ mensagem }}</span>
          <BaseButton variant="ghost" size="sm" @click="carregar()">Tentar novamente</BaseButton>
        </BaseAlert>

        <MeuPerfil
          v-if="estado === 'agenda' && aba === 'perfil'"
          :preferencias="preferencias"
          @atualizou="carregarPreferencias"
        />

        <template v-if="estado === 'agenda' && aba === 'contatos'">
          <div class="titulo">
            <div>
              <h1>Contatos</h1>
              <p>Seu diretório de nomes, e-mails e telefones.</p>
            </div>
            <BaseButton @click="abrirFormulario(null)">Novo contato</BaseButton>
          </div>
          <p role="status" class="retorno">{{ aviso }}</p>
          <section class="painel" aria-label="Lista da agenda">
            <BarraDeBuscaContatos
              v-model="busca"
              :carregando="carregando"
              @buscar="aplicarBuscaImediata"
              @limpar="limparBusca"
            />
            <p v-if="carregando" class="estado" role="status">Carregando contatos…</p>
            <p v-else-if="!mensagem && !pagina.itens.length" class="estado">
              {{ termoAplicado ? 'Nenhum contato encontrado.' : 'Sua agenda ainda está vazia.' }}
            </p>
            <ListaDeContatos
              v-else-if="!mensagem"
              :contatos="pagina.itens"
              @editar="abrirFormulario"
              @excluir="confirmarExclusao"
            />
            <nav v-if="pagina.total > pagina.tamanho" class="paginacao" aria-label="Páginas de contatos">
              <BaseButton
                variant="ghost"
                :disabled="carregando || pagina.pagina === 1"
                @click="carregar(pagina.pagina - 1)"
              >
                Anterior
              </BaseButton>
              <span>Página {{ pagina.pagina }} de {{ Math.ceil(pagina.total / pagina.tamanho) }}</span>
              <BaseButton
                variant="ghost"
                :disabled="carregando || pagina.pagina * pagina.tamanho >= pagina.total"
                @click="carregar(pagina.pagina + 1)"
              >
                Próxima
              </BaseButton>
            </nav>
          </section>
        </template>

        <BaseModal
          v-model:visible="formulario"
          :title="selecionado ? 'Editar contato' : 'Novo contato'"
          :closable="!ocupado"
          :close-on-escape="!ocupado"
        >
          <BaseAlert v-if="falhaNoDialogo" severity="error">{{ falhaNoDialogo }}</BaseAlert>
          <p v-if="diagnostico" class="campo-dica">Código de suporte · {{ diagnostico }}</p>
          <FormularioDeContato
            v-if="formulario"
            :inicial="selecionado ?? rascunhoChat"
            :veio-do-chat="!!rascunhoChat && !selecionado"
            :erros="erros"
            :salvando="ocupado"
            @salvar="salvar"
            @cancelar="formulario = false"
            @imagem="arquivo => (avatarPendente = arquivo)"
          />
        </BaseModal>

        <ModalExclusaoContato
          v-if="exclusao"
          :contato="exclusao"
          :ocupado="ocupado"
          :erro="falhaNoDialogo"
          @confirmar="excluir"
          @cancelar="exclusao = null"
        />
      </main>
    </div>

    <ChatAjudaFlutuante
      :conectado="estado === 'agenda'"
      :contexto="contextoChat"
      @acao="executarAcaoChat"
      @rascunho="revisarRascunho"
      @buscar="buscarPeloChat"
    />
  </div>
</template>

<style scoped>
.banner-acesso {
  max-width: 27rem;
  margin: 0 auto 0.75rem;
}

.paginacao {
  border-top: 1px solid var(--border-subtle);
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 0.65rem 0.9rem;
  gap: 0.5rem;
}
</style>
