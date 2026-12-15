<script setup lang="ts">
import { onMounted, ref } from 'vue'
import BaseAlert from './components/ui/BaseAlert.vue'
import BaseButton from './components/ui/BaseButton.vue'
import BaseInput from './components/ui/BaseInput.vue'
import CampoTelefone from './CampoTelefone.vue'
import SeletorDeImagem from './SeletorDeImagem.vue'
import { solicitar, type Perfil, type Preferencias } from './services/api'
import { deTelefone, type NumeroDeTelefone } from './telefone'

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

async function executar(acao: () => Promise<void>, sucesso = '') {
  if (ocupado.value) return
  ocupado.value = true
  aviso.value = erro.value = ''
  try { await acao(); aviso.value = sucesso }
  catch (falha) { erro.value = falha instanceof Error ? falha.message : 'Tente novamente.' }
  finally { ocupado.value = false }
}

async function carregar() {
  perfil.value = await solicitar<Perfil>('/api/perfil')
  telefone.value = deTelefone(perfil.value.telefone, perfil.value.paisTelefone)
}

function salvarPerfil() {
  return executar(async () => {
    await solicitar('/api/perfil', 'PUT', {
      nome: perfil.value!.nome, paisTelefone: telefone.value.paisIso, numeroNacional: telefone.value.numeroNacional,
    })
  }, 'Perfil atualizado.')
}

function alterarSenha() {
  return executar(async () => {
    await solicitar('/api/perfil/senha', 'PUT', { atual: senhaAtual.value, nova: senhaNova.value })
    senhaAtual.value = senhaNova.value = ''
  }, 'Senha atualizada.')
}

async function gravarAparencia() {
  await solicitar('/api/perfil/preferencias', 'PUT', aparencia.value)
  emitir('atualizou')
}

function midia(finalidade: 'avatar' | 'papel-de-parede', arquivo?: File) {
  return executar(async () => {
    const dados = new FormData()
    if (arquivo) dados.append('arquivo', arquivo)
    const retorno = await solicitar<{ id: string }>('/api/perfil/' + finalidade, arquivo ? 'PUT' : 'DELETE', arquivo ? dados : undefined)
    if (finalidade === 'avatar') perfil.value!.avatarId = retorno?.id ?? null
    else {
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
    <h1>Meu Perfil</h1>
    <BaseAlert v-if="erro" severity="error">{{ erro }}</BaseAlert>
    <p v-if="aviso" role="status">{{ aviso }}</p>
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
        <SeletorDeImagem id="avatar-perfil" titulo="Foto de perfil" uso="avatar" :atual="perfil.avatarId"
          :desabilitado="ocupado" @selecionar="arquivo => midia('avatar', arquivo)" @remover="midia('avatar')" />
      </div>
      <div class="painel secao-perfil">
        <h2>Aparência</h2>
        <form class="formulario" @submit.prevent="executar(gravarAparencia, 'Preferências salvas.')">
          <div class="campo"><label for="tema">Tema</label><select id="tema" v-model="aparencia.tema"><option value="claro">Claro</option><option value="escuro">Escuro</option></select></div>
          <div class="campo"><label for="papel">Papel de parede</label><select id="papel" v-model="aparencia.papelDeParede">
            <option value="padrao">Padrão</option><option value="aurora">Aurora</option><option value="areia">Areia</option>
            <option value="trama">Trama</option><option v-if="aparencia.papelDeParedeId" value="personalizado">Minha imagem</option>
          </select></div>
          <BaseButton type="submit" :loading="ocupado">Salvar aparência</BaseButton>
        </form>
        <SeletorDeImagem id="papel-personalizado" titulo="Imagem de fundo personalizada" uso="papel" :atual="aparencia.papelDeParedeId"
          :desabilitado="ocupado" @selecionar="arquivo => midia('papel-de-parede', arquivo)" @remover="midia('papel-de-parede')" />
      </div>
      <div class="painel secao-perfil">
        <h2>Segurança</h2>
        <form class="formulario" @submit.prevent="alterarSenha">
          <BaseInput id="senha-atual" v-model="senhaAtual" label="Senha atual" type="password" autocomplete="current-password" required />
          <BaseInput id="senha-nova" v-model="senhaNova" label="Nova senha" type="password" autocomplete="new-password" minlength="8" required />
          <BaseButton type="submit" :loading="ocupado">Alterar senha</BaseButton>
        </form>
      </div>
    </template>
  </section>
</template>
