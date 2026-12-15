<script setup lang="ts">
import { nextTick, onMounted, ref } from 'vue'
import AcessoDaAgenda from './components/auth/AcessoDaAgenda.vue'
import CadastroDaAgenda from './components/auth/CadastroDaAgenda.vue'
import CabecalhoDaAplicacao from './components/layout/CabecalhoDaAplicacao.vue'
import NavegacaoPrincipal from './components/layout/NavegacaoPrincipal.vue'
import BaseAlert from './components/ui/BaseAlert.vue'
import BaseButton from './components/ui/BaseButton.vue'
import BaseModal from './components/ui/BaseModal.vue'
import { useTema } from './composables/useTema'
import FormularioDeContato from './FormularioDeContato.vue'
import MeuPerfil from './MeuPerfil.vue'
import { urlDaMidia } from './imagens'
import TabelaDeContatos from './TabelaDeContatos.vue'
import { ErroDaApi, solicitar, type Contato, type DadosContato, type Pagina } from './services/api'

const endereco = new URL(window.location.href)
const verificarCadastro = endereco.searchParams.get('cadastro') === 'verificar'
const tokenDoCadastro = ref(new URLSearchParams(endereco.hash.slice(1)).get('token') ?? undefined)
if (verificarCadastro) window.history.replaceState(null, '', endereco.pathname)

const emailCadastrado = ref('')
const estado = ref<'iniciando' | 'acesso' | 'agenda' | 'cadastro'>(verificarCadastro ? 'cadastro' : 'iniciando')
const pagina = ref<Pagina>({ itens: [], pagina: 1, tamanho: 10, total: 0 })
const busca = ref('')
const termoAplicado = ref('')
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
const aba = ref<'contatos' | 'perfil'>('contatos')
const avatarPendente = ref<File | null>()
let geracaoSessao = 0

const {
  preferencias,
  ehEscuro,
  limparPreferencias,
  carregarPreferencias: buscarPreferencias,
  alternarTemaRapido,
} = useTema()

async function carregarPreferencias() {
  const geracao = geracaoSessao
  try {
    const dados = await solicitar<typeof preferencias.value>('/api/perfil/preferencias')
    if (estado.value === 'agenda' && geracao === geracaoSessao) {
      preferencias.value = dados
    }
  } catch {
    void buscarPreferencias
  }
}

async function carregar(numero = 1) {
  carregando.value = true
  mensagem.value = ''
  const consulta = new URLSearchParams({ busca: termoAplicado.value, pagina: String(numero), tamanho: '10' })
  try {
    pagina.value = await solicitar<Pagina>('/api/contatos?' + consulta)
    const abriuSessao = estado.value !== 'agenda'
    estado.value = 'agenda'
    if (abriuSessao) void carregarPreferencias()
  } catch (falha) {
    if (falha instanceof ErroDaApi && falha.status === 401) {
      limparSessao()
    } else {
      mensagem.value = 'Não foi possível carregar os contatos.'
    }
  } finally {
    carregando.value = false
  }
}

function buscar() {
  termoAplicado.value = busca.value.trim()
  void carregar()
}

function abrir(contato: Contato | null) {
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
        await solicitar('/api/contatos/' + salvo.id + '/avatar', arquivo ? 'PUT' : 'DELETE', arquivo ? corpo : undefined)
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

function mostrarFalha(falha: unknown) {
  if (falha instanceof ErroDaApi) {
    if (falha.status === 401) {
      falhaNoDialogo.value = 'Sua sessão expirou. Copie os dados que deseja preservar, feche a janela e entre novamente.'
      return
    }
    diagnostico.value = [falha.problema.codigo, falha.problema.traceId].filter(Boolean).join(' · ')
  }
  falhaNoDialogo.value = 'Não foi possível concluir a operação. Tente novamente.'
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
  pagina.value = { itens: [], pagina: 1, tamanho: 10, total: 0 }
  limparPreferencias()
  aba.value = 'contatos'
  busca.value = termoAplicado.value = aviso.value = ''
  estado.value = 'acesso'
}

function voltarParaAcesso(email = '') {
  tokenDoCadastro.value = undefined
  emailCadastrado.value = email
  estado.value = 'acesso'
}

onMounted(() => {
  if (!verificarCadastro) void carregar()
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
        <AcessoDaAgenda
          v-if="estado === 'acesso'"
          :email-inicial="emailCadastrado"
          @entrou="carregar()"
          @cadastrar="estado = 'cadastro'"
        />

        <CadastroDaAgenda
          v-else-if="estado === 'cadastro'"
          :token-inicial="tokenDoCadastro"
          @voltar="voltarParaAcesso()"
          @concluiu="voltarParaAcesso"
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
            <BaseButton @click="abrir(null)">Novo contato</BaseButton>
          </div>
          <p role="status" class="retorno">{{ aviso }}</p>
          <section class="painel" aria-label="Lista da agenda">
            <form class="busca" role="search" @submit.prevent="buscar">
              <input
                v-model="busca"
                type="search"
                aria-label="Buscar por nome, e-mail ou telefone"
                placeholder="Nome, e-mail ou telefone"
                maxlength="120"
              />
              <BaseButton variant="secondary" type="submit" :disabled="carregando">Buscar</BaseButton>
            </form>
            <p v-if="carregando" class="estado" role="status">Carregando contatos…</p>
            <p v-else-if="!mensagem && !pagina.itens.length" class="estado">
              {{ termoAplicado ? 'Nenhum contato encontrado.' : 'Sua agenda ainda está vazia.' }}
            </p>
            <TabelaDeContatos
              v-else-if="!mensagem"
              :contatos="pagina.itens"
              @editar="abrir"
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
            :inicial="selecionado"
            :erros="erros"
            :salvando="ocupado"
            @salvar="salvar"
            @cancelar="formulario = false"
            @imagem="arquivo => (avatarPendente = arquivo)"
          />
        </BaseModal>

        <BaseModal
          :visible="!!exclusao"
          title="Excluir contato"
          :closable="!ocupado"
          :close-on-escape="!ocupado"
          @update:visible="visivel => { if (!visivel) exclusao = null }"
        >
          <p>Excluir <strong>{{ exclusao?.nome }}</strong> da sua agenda?</p>
          <BaseAlert v-if="falhaNoDialogo" severity="error">{{ falhaNoDialogo }}</BaseAlert>
          <div class="acoes">
            <BaseButton variant="ghost" :disabled="ocupado" @click="exclusao = null">Cancelar</BaseButton>
            <BaseButton variant="danger" :loading="ocupado" @click="excluir">Excluir contato</BaseButton>
          </div>
        </BaseModal>
      </main>
    </div>
  </div>
</template>

<style scoped>
.busca {
  display: flex;
  padding: 1rem;
  gap: 0.6rem;
}

.busca input {
  flex: 1;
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
