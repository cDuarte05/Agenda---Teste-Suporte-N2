<script setup lang="ts">
import { onMounted, ref } from 'vue'
import Button from 'primevue/button'
import InputText from 'primevue/inputtext'
import Message from 'primevue/message'
import CampoTelefone from './CampoTelefone.vue'
import SeletorDeImagem from './SeletorDeImagem.vue'
import { solicitar, type Perfil, type Preferencias } from './api'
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
    <Message v-if="erro" severity="error">{{ erro }}</Message>
    <p v-if="aviso" role="status">{{ aviso }}</p>
    <p v-if="!perfil && ocupado" role="status">Carregando perfil…</p>
    <Button v-if="!perfil && erro" label="Tentar novamente" @click="executar(carregar)" />
    <template v-if="perfil">
      <div class="painel secao-perfil">
        <h2>Dados pessoais</h2>
        <form class="formulario" @submit.prevent="salvarPerfil">
          <div class="campo"><label for="perfil-nome">Nome</label><InputText id="perfil-nome" v-model="perfil.nome" required maxlength="120" /></div>
          <div class="campo"><label for="perfil-email">E-mail</label><InputText id="perfil-email" :model-value="perfil.email" readonly /></div>
          <CampoTelefone id="perfil-telefone" v-model="telefone" seletor-embutido />
          <Button label="Salvar perfil" type="submit" :loading="ocupado" />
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
          <Button label="Salvar aparência" type="submit" :loading="ocupado" />
        </form>
        <SeletorDeImagem id="papel-personalizado" titulo="Imagem de fundo personalizada" uso="papel" :atual="aparencia.papelDeParedeId"
          :desabilitado="ocupado" @selecionar="arquivo => midia('papel-de-parede', arquivo)" @remover="midia('papel-de-parede')" />
      </div>
      <div class="painel secao-perfil">
        <h2>Segurança</h2>
        <form class="formulario" @submit.prevent="alterarSenha">
          <div class="campo"><label for="senha-atual">Senha atual</label><InputText id="senha-atual" v-model="senhaAtual" type="password" autocomplete="current-password" required /></div>
          <div class="campo"><label for="senha-nova">Nova senha</label><InputText id="senha-nova" v-model="senhaNova" type="password" autocomplete="new-password" minlength="8" required /></div>
          <Button label="Alterar senha" type="submit" :loading="ocupado" />
        </form>
      </div>
    </template>
  </section>
</template>
