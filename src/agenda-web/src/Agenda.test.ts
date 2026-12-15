import { mount } from '@vue/test-utils'
import { describe, expect, it, vi } from 'vitest'
import PrimeVue from 'primevue/config'
import FormularioDeContato from './FormularioDeContato.vue'
import TabelaDeContatos from './TabelaDeContatos.vue'
import { solicitar } from './api'

const global = { plugins: [PrimeVue] }
const dados = { nome: 'Ana Lima', email: 'ana@example.com', telefone: '+5511987654321' }

describe('formulário de contato', () => {
  it('reutiliza o formulário de cadastro na edição e envia os valores atualizados', async () => {
    const tela = mount(FormularioDeContato, { global, props: { inicial: dados, erros: {}, salvando: false } })
    expect((tela.get('#nome').element as HTMLInputElement).value).toBe(dados.nome)
    await tela.get('#telefone').setValue('(11) 3456-7890')
    await tela.get('form').trigger('submit')
    expect(tela.emitted('salvar')).toEqual([[{ ...dados, telefone: '+551134567890', paisTelefone: 'BR' }]])
  })

  it('preserva os valores ao apresentar um conflito no e-mail', async () => {
    const tela = mount(FormularioDeContato, { global, props: { inicial: dados, erros: {}, salvando: false } })
    await tela.get('#nome').setValue('Ana Santos')
    await tela.setProps({ erros: { email: ['E-mail já cadastrado.'] } })
    expect((tela.get('#nome').element as HTMLInputElement).value).toBe('Ana Santos')
    expect(tela.get('#email').attributes('aria-describedby')).toBe('erro-email')
    expect(tela.get('#erro-email').text()).toBe('E-mail já cadastrado.')
  })
})

it('associa a ação de exclusão ao contato apresentado', async () => {
  const contato = { ...dados, id: 'contato-a' }
  const tela = mount(TabelaDeContatos, { global, props: { contatos: [contato] } })
  await tela.get('button[aria-label="Excluir Ana Lima"]').trigger('click')
  expect(tela.emitted('excluir')).toEqual([[contato]])
})

it('aceita uma conclusão de cadastro 201 sem corpo', async () => {
  const requisicao = vi.spyOn(globalThis, 'fetch')
    .mockResolvedValueOnce(Response.json({ token: 'exemplo' }))
    .mockResolvedValueOnce(new Response(null, { status: 201 }))

  try {
    await expect(solicitar<void>('/api/cadastro/conclusoes', 'POST', {})).resolves.toBeUndefined()
  } finally {
    requisicao.mockRestore()
  }
})
