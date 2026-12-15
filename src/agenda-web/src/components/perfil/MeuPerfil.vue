<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import BaseAlert from '../ui/BaseAlert.vue'
import BaseButton from '../ui/BaseButton.vue'
import BaseInput from '../ui/BaseInput.vue'
import BaseSelect from '../ui/BaseSelect.vue'
import CampoTelefone from '../telefone/CampoTelefone.vue'
import SeletorDeImagem from './SeletorDeImagem.vue'
import { solicitar, type Perfil, type Preferencias } from '../../services/api'
import { deTelefone, type NumeroDeTelefone } from '../../utils/telefone'

const props = defineProps<{ preferencias: Preferencias }>()
const emitir = defineEmits<{ atualizou: [] }>()

const perfil = ref<Perfil>()
const telefone = ref<NumeroDeTelefone>({ paisIso: 'BR', numeroNacional: '' })
const aparencia = ref({ ...props.preferencias })
const senhaAtual = ref('')
const senhaNova = ref('')
const aviso = ref('')
const erro = ref('')
const ocupado = ref(false)

const opcoesTema = [
  { value: 'claro', label: 'Claro' },
  { value: 'escuro', label: 'Escuro' },
]

const opcoesPapel = computed(() => {
  const base = [
    { value: 'padrao', label: 'Padrão' },
    { value: 'aurora', label: 'Aurora' },
    { value: 'areia', label: 'Areia' },
    { value: 'trama', label: 'Trama' },
  ]
  if (aparencia.value.papelDeParedeId) {
    base.push({ value: 'personalizado', label: 'Minha imagem' })
  }
  return base
})

async function executar(acao: () => Promise<void>, sucesso = '') {
  if (ocupado.value) return
  ocupado.value = true
  aviso.value = erro.value = ''
  try {
    await acao()
    aviso.value = sucesso
  } catch (falha) {
    erro.value = falha instanceof Error ? falha.message : 'Tente novamente.'
  } finally {
    ocupado.value = false
  }
}

async function carregar() {
  perfil.value = await solicitar<Perfil>('/api/perfil')
  telefone.value = deTelefone(perfil.value.telefone, perfil.value.paisTelefone)
}

function salvarPerfil() {
  return executar(async () => {
    await solicitar('/api/perfil', 'PUT', {
      nome: perfil.value!.nome,
      paisTelefone: telefone.value.paisIso,
      numeroNacional: telefone.value.numeroNacional,
    })
  }, 'Perfil atualizado.')
}

function alterarSenha() {
  return executar(async () => {
    await solicitar('/api/perfil/senha', 'PUT', {
      atual: senhaAtual.value,
      nova: senhaNova.value,
    })
    senhaAtual.value = senhaNova.value = ''
  }, 'Senha atualizada.')
}

async function gravarAparencia() {
  await solicitar('/api/perfil/preferencias', 'PUT', aparencia.value)
  emitir('atualizou')
}

function restaurarPadrao() {
  aparencia.value.tema = 'claro'
  aparencia.value.papelDeParede = 'padrao'
  return executar(gravarAparencia, 'Aparência restaurada para o padrão.')
}

function midia(finalidade: 'avatar' | 'papel-de-parede', arquivo?: File) {
  return executar(async () => {
    const dados = new FormData()
    if (arquivo) dados.append('arquivo', arquivo)
    const retorno = await solicitar<{ id: string }>(
      '/api/perfil/' + finalidade,
      arquivo ? 'PUT' : 'DELETE',
      arquivo ? dados : undefined,
    )
    if (finalidade === 'avatar') {
      perfil.value!.avatarId = retorno?.id ?? null
    } else {
      aparencia.value.papelDeParedeId = retorno?.id ?? null
      aparencia.value.papelDeParede = retorno ? 'personalizado' : 'padrao'
      await gravarAparencia()
    }
  }, arquivo ? 'Imagem salva.' : 'Imagem removida.')
}

onMounted(() => executar(carregar))
</script>

<template>
  <section class="perfil-agenda">
    <div class="titulo">
      <div>
        <h1>Meu Perfil</h1>
        <p>Gerencie seus dados, foto comprimida e tema visual da agenda.</p>
      </div>
    </div>

    <BaseAlert v-if="erro" severity="error">{{ erro }}</BaseAlert>
    <p v-if="aviso" role="status" class="retorno">{{ aviso }}</p>
    <p v-if="!perfil && ocupado" role="status">Carregando perfil…</p>
    <BaseButton v-if="!perfil && erro" @click="executar(carregar)">Tentar novamente</BaseButton>

    <template v-if="perfil">
      <div class="painel secao-perfil">
        <h2>Dados pessoais</h2>
        <form class="formulario" @submit.prevent="salvarPerfil">
          <BaseInput id="perfil-nome" v-model="perfil.nome" label="Nome" required maxlength="120" />
          <BaseInput id="perfil-email" :model-value="perfil.email" label="E-mail" readonly />
          <CampoTelefone id="perfil-telefone" v-model="telefone" />
          <BaseButton type="submit" :loading="ocupado">Salvar perfil</BaseButton>
        </form>
        <SeletorDeImagem
          id="avatar-perfil"
          titulo="Foto de perfil"
          uso="avatar"
          :atual="perfil.avatarId"
          :desabilitado="ocupado"
          @selecionar="arquivo => midia('avatar', arquivo)"
          @remover="midia('avatar')"
        />
      </div>

      <div class="painel secao-perfil">
        <h2>Aparência</h2>
        <form class="formulario" @submit.prevent="executar(gravarAparencia, 'Preferências salvas.')">
          <BaseSelect id="tema" v-model="aparencia.tema" label="Tema" :options="opcoesTema" :disabled="ocupado" />
          <BaseSelect
            id="papel"
            v-model="aparencia.papelDeParede"
            label="Papel de parede"
            :options="opcoesPapel"
            :disabled="ocupado"
          />
          <div class="galeria-papeis" role="group" aria-label="Prévia rápida dos papéis de parede">
            <button
              v-for="opcao in opcoesPapel"
              :key="opcao.value"
              type="button"
              class="cartao-papel"
              :class="['fundo-' + opcao.value, { ativo: aparencia.papelDeParede === opcao.value }]"
              :disabled="ocupado"
              @click="aparencia.papelDeParede = opcao.value"
            >
              <span>{{ opcao.label }}</span>
            </button>
          </div>
          <div class="acoes">
            <BaseButton variant="ghost" :disabled="ocupado" @click="restaurarPadrao">
              Restaurar padrão
            </BaseButton>
            <BaseButton type="submit" :loading="ocupado">Salvar aparência</BaseButton>
          </div>
        </form>
        <SeletorDeImagem
          id="papel-personalizado"
          titulo="Imagem de fundo personalizada"
          uso="papel"
          :atual="aparencia.papelDeParedeId"
          :desabilitado="ocupado"
          @selecionar="arquivo => midia('papel-de-parede', arquivo)"
          @remover="midia('papel-de-parede')"
        />
      </div>

      <div class="painel secao-perfil">
        <h2>Segurança</h2>
        <form class="formulario" @submit.prevent="alterarSenha">
          <BaseInput
            id="senha-atual"
            v-model="senhaAtual"
            label="Senha atual"
            type="password"
            autocomplete="current-password"
            required
          />
          <BaseInput
            id="senha-nova"
            v-model="senhaNova"
            label="Nova senha"
            type="password"
            autocomplete="new-password"
            minlength="8"
            required
          />
          <BaseButton type="submit" :loading="ocupado">Alterar senha</BaseButton>
        </form>
      </div>
    </template>
  </section>
</template>

<style scoped>
.perfil-agenda {
  display: grid;
  gap: 1rem;
  max-width: 44rem;
}

.secao-perfil {
  padding: 1.15rem;
}

.galeria-papeis {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(6.5rem, 1fr));
  gap: 0.5rem;
}

.cartao-papel {
  min-height: 44px;
  padding: 0.5rem;
  border-radius: var(--radius-sm);
  border: 2px solid var(--border-subtle);
  color: var(--text-primary);
  font-weight: 600;
  font-size: 0.85rem;
  cursor: pointer;
}

.cartao-papel.ativo {
  border-color: var(--accent);
}
</style>
