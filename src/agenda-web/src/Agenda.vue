<script setup lang="ts">
import { nextTick, onMounted, ref, watch } from 'vue'
import Button from 'primevue/button'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import Message from 'primevue/message'
import AcessoDaAgenda from './AcessoDaAgenda.vue'
import CadastroDaAgenda from './CadastroDaAgenda.vue'
import CabecalhoDaAplicacao from './CabecalhoDaAplicacao.vue'
import FormularioDeContato from './FormularioDeContato.vue'
import AjudaDaAgenda from './AjudaDaAgenda.vue'
import MeuPerfil from './MeuPerfil.vue'
import { urlDaMidia } from './imagens'
import TabelaDeContatos from './TabelaDeContatos.vue'
import { ErroDaApi, solicitar, type Contato, type DadosContato, type Pagina, type Preferencias } from './api'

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
const aba = ref<'contatos' | 'perfil' | 'ajuda'>('contatos')
const padrao: Preferencias = { tema: 'claro', papelDeParede: 'padrao', papelDeParedeId: null }
const preferencias = ref<Preferencias>({ ...padrao })
const avatarPendente = ref<File | null>()
let geracaoSessao = 0
watch(() => preferencias.value.tema,
  tema => document.documentElement.classList.toggle('agenda-escura', tema === 'escuro'))

async function carregarPreferencias() {
  const geracao = geracaoSessao
  try {
    const dados = await solicitar<Preferencias>('/api/perfil/preferencias')
    if (estado.value === 'agenda' && geracao === geracaoSessao) preferencias.value = dados
  } catch { /* A lista continua disponível com o tema atual. */ }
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
    const salvo = await solicitar<Contato>(contato ? '/api/contatos/' + contato.id : '/api/contatos', contato ? 'PUT' : 'POST', dados)
    if (avatarPendente.value !== undefined) {
      try {
        const arquivo = avatarPendente.value
        const corpo = new FormData()
        if (arquivo) corpo.append('arquivo', arquivo)
        await solicitar('/api/contatos/' + salvo.id + '/avatar', arquivo ? 'PUT' : 'DELETE', arquivo ? corpo : undefined)
      } catch (falha) {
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
  preferencias.value = { ...padrao }
  aba.value = 'contatos'
  busca.value = termoAplicado.value = aviso.value = ''
  estado.value = 'acesso'
}

function voltarParaAcesso(email = '') {
  tokenDoCadastro.value = undefined
  emailCadastrado.value = email
  estado.value = 'acesso'
}

onMounted(() => { if (!verificarCadastro) void carregar() })
</script>

<template>
  <div class="aplicacao" :class="['tema-' + preferencias.tema, 'fundo-' + preferencias.papelDeParede]"
    :style="preferencias.papelDeParede === 'personalizado' && preferencias.papelDeParedeId
      ? { '--papel': 'url(' + urlDaMidia(preferencias.papelDeParedeId) + ')' } : undefined">
  <CabecalhoDaAplicacao :conectado="estado === 'agenda'" @sair="sair" />
  <div :class="{ 'layout-agenda': estado === 'agenda' }" class="largura">
    <nav v-if="estado === 'agenda'" class="navegacao-agenda" aria-label="Seções da agenda">
      <Button label="Contatos" text :aria-current="aba === 'contatos' ? 'page' : undefined" @click="aba = 'contatos'" />
      <Button label="Meu Perfil" text :aria-current="aba === 'perfil' ? 'page' : undefined" @click="aba = 'perfil'" />
      <Button label="Ajuda" text :aria-current="aba === 'ajuda' ? 'page' : undefined" @click="aba = 'ajuda'" />
    </nav>
  <main>
    <AjudaDaAgenda v-if="estado === 'agenda' && aba === 'ajuda'" />
    <AcessoDaAgenda v-if="estado === 'acesso'" :email-inicial="emailCadastrado" @entrou="carregar()"
      @cadastrar="estado = 'cadastro'" />
    <CadastroDaAgenda v-else-if="estado === 'cadastro'" :token-inicial="tokenDoCadastro"
      @voltar="voltarParaAcesso()" @concluiu="voltarParaAcesso" />
    <p v-else-if="estado === 'iniciando' && carregando" role="status">Carregando agenda…</p>
    <Message v-if="mensagem" severity="error">{{ mensagem }} <Button label="Tentar novamente" text @click="carregar()" /></Message>
    <MeuPerfil v-if="estado === 'agenda' && aba === 'perfil'" :preferencias="preferencias" @atualizou="carregarPreferencias" />
    <template v-if="estado === 'agenda' && aba === 'contatos'">
      <div class="titulo">
        <div><h1>Contatos</h1><p>Seu diretório de nomes, e-mails e telefones.</p></div>
        <Button label="Novo contato" @click="abrir(null)" />
      </div>
      <p role="status" class="retorno">{{ aviso }}</p>
      <section class="painel" aria-label="Lista da agenda">
        <form class="busca" role="search" @submit.prevent="buscar">
          <InputText v-model="busca" type="search" aria-label="Buscar por nome, e-mail ou telefone" placeholder="Nome, e-mail ou telefone" maxlength="120" />
          <Button label="Buscar" severity="secondary" type="submit" :disabled="carregando" />
        </form>
        <p v-if="carregando" class="estado" role="status">Carregando contatos…</p>
        <p v-else-if="!mensagem && !pagina.itens.length" class="estado">{{ termoAplicado ? 'Nenhum contato encontrado.' : 'Sua agenda ainda está vazia.' }}</p>
        <TabelaDeContatos v-else-if="!mensagem" :contatos="pagina.itens" @editar="abrir" @excluir="confirmarExclusao" />
        <nav v-if="pagina.total > pagina.tamanho" class="paginacao" aria-label="Páginas de contatos">
          <Button label="Anterior" text :disabled="carregando || pagina.pagina === 1" @click="carregar(pagina.pagina - 1)" />
          <span>Página {{ pagina.pagina }} de {{ Math.ceil(pagina.total / pagina.tamanho) }}</span>
          <Button label="Próxima" text :disabled="carregando || pagina.pagina * pagina.tamanho >= pagina.total" @click="carregar(pagina.pagina + 1)" />
        </nav>
      </section>
    </template>
    <Dialog v-model:visible="formulario" modal :header="selecionado ? 'Editar contato' : 'Novo contato'"
      :closable="!ocupado" :close-on-escape="!ocupado" class="dialogo">
      <Message v-if="falhaNoDialogo" severity="error">{{ falhaNoDialogo }}</Message>
      <p v-if="diagnostico" class="diagnostico">Código de suporte · {{ diagnostico }}</p>
      <FormularioDeContato v-if="formulario" :inicial="selecionado" :erros="erros" :salvando="ocupado"
        @salvar="salvar" @cancelar="formulario = false" @imagem="arquivo => avatarPendente = arquivo" />
    </Dialog>
    <Dialog :visible="!!exclusao" modal header="Excluir contato" :closable="!ocupado" :close-on-escape="!ocupado"
      class="dialogo" @update:visible="visivel => { if (!visivel) exclusao = null }">
      <p>Excluir <strong>{{ exclusao?.nome }}</strong> da sua agenda?</p>
      <Message v-if="falhaNoDialogo" severity="error">{{ falhaNoDialogo }}</Message>
      <div class="acoes">
        <Button label="Cancelar" severity="secondary" text autofocus :disabled="ocupado" @click="exclusao = null" />
        <Button label="Excluir contato" severity="danger" :loading="ocupado" @click="excluir" />
      </div>
    </Dialog>
  </main>
  </div>
  </div>
</template>
