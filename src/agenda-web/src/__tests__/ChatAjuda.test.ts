import { flushPromises, mount } from '@vue/test-utils'
import { describe, expect, it, vi } from 'vitest'
import ChatAjudaFlutuante from '../components/ajuda/ChatAjudaFlutuante.vue'
import ChatAjudaPainel from '../components/ajuda/ChatAjudaPainel.vue'
import { opcoesPrimeVue } from './setupPrimeVue'

describe('widget de chat flutuante de ajuda (PrimeVue)', () => {
  it('abre e fecha o painel a partir da bolha flutuante', async () => {
    const tela = mount(ChatAjudaFlutuante, {
      ...opcoesPrimeVue,
      props: { conectado: true, contexto: 'contatos' },
    })
    const bolha = tela.get('button.chat-bolha')
    expect(bolha.attributes('aria-expanded')).toBe('false')
    await bolha.trigger('click')
    await flushPromises()
    expect(bolha.attributes('aria-expanded')).toBe('true')
    expect(tela.find('[role="dialog"]').exists()).toBe(true)
  })

  it('remove mensagens bloqueantes antigas e oferece sugestões contextuais', async () => {
    const painel = mount(ChatAjudaPainel, {
      ...opcoesPrimeVue,
      props: { conectado: true, contexto: 'contatos' },
    })
    const texto = painel.text()
    expect(texto).not.toContain('Descreva o problema sem endereços, telefones ou credenciais.')
    expect(texto).not.toContain('Ex. Meu link de cadastro expirou')
    expect(texto).toContain('Como cadastrar um contato por frase?')
    expect(texto).toContain('Como usar telefone com DDI?')
  })

  it('permite envio livre com e-mail ou telefone sem bloquear e higieniza para a API', async () => {
    const fetchSpy = vi
      .spyOn(globalThis, 'fetch')
      .mockResolvedValueOnce(Response.json({ token: 'csrf-1' }))
      .mockResolvedValueOnce(
        Response.json({
          resposta: 'Use a busca ou edite o contato existente.',
          modo: 'gerado',
          fontes: [
            {
              id: 'kb-001-1',
              titulo: 'KB-001 | E-mail duplicado',
              secao: 'Diagnóstico',
              trecho: 'Verifique se o e-mail já está na lista.',
            },
          ],
        }),
      )

    try {
      const painel = mount(ChatAjudaPainel, {
        ...opcoesPrimeVue,
        props: { conectado: true, contexto: 'contatos' },
      })
      const pergunta = 'Erro ao salvar ana@example.com com telefone (19) 99999-9999'
      await painel.get('textarea').setValue(pergunta)
      await painel.get('form.chat-entrada').trigger('submit')
      await flushPromises()

      expect(painel.text()).toContain(pergunta)
      expect(painel.text()).toContain('Use a busca ou edite o contato existente.')
      const corpoEnviado = JSON.parse(String(fetchSpy.mock.calls[1]?.[1]?.body))
      expect(corpoEnviado.pergunta).not.toContain('ana@example.com')
      expect(corpoEnviado.pergunta).not.toContain('99999-9999')
    } finally {
      fetchSpy.mockRestore()
    }
  })

  it('envia o cadastro por frase somente à API de rascunhos e abre a revisão', async () => {
    const dados = { nome: 'Henrique', email: 'henrique@example.com', telefone: '11987654321' }
    const fetchSpy = vi.spyOn(globalThis, 'fetch')
      .mockResolvedValueOnce(Response.json({ token: 'csrf-1' }))
      .mockResolvedValueOnce(Response.json(dados))
    try {
      const painel = mount(ChatAjudaPainel, {
        ...opcoesPrimeVue,
        props: { conectado: true, contexto: 'contatos' },
      })
      await painel.get('textarea').setValue('Adicione Henrique com telefone 11987654321 e e-mail henrique@example.com')
      await painel.get('form.chat-entrada').trigger('submit')
      await flushPromises()
      expect(fetchSpy.mock.calls.map(([rota]) => rota)).toEqual(['/api/sessao/token', '/api/contatos/rascunhos'])
      expect(painel.emitted('rascunho')).toEqual([[dados]])
    } finally {
      fetchSpy.mockRestore()
    }
  })

  it('encaminha a busca para a lista autenticada', async () => {
    const painel = mount(ChatAjudaPainel, {
      ...opcoesPrimeVue,
      props: { conectado: true, contexto: 'contatos' },
    })
    await painel.get('textarea').setValue('Busque contato henrique@example.com')
    await painel.get('form.chat-entrada').trigger('submit')
    expect(painel.emitted('buscar')).toEqual([['henrique@example.com']])
  })

  it('emite ação assistida a partir das sugestões em contexto de acesso', async () => {
    const painel = mount(ChatAjudaPainel, {
      ...opcoesPrimeVue,
      props: { conectado: false, contexto: 'acesso' },
    })
    await painel.get('button.chip-sugestao').trigger('click')
    await flushPromises()
    const botaoAcao = painel.get('.bolha-acoes button')
    expect(botaoAcao.text()).toContain('Abrir recuperação de senha')
    await botaoAcao.trigger('click')
    expect(painel.emitted('acao')).toEqual([['recuperar-senha']])
  })
})
