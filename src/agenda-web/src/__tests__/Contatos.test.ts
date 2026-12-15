import { mount } from '@vue/test-utils'
import { describe, expect, it, vi } from 'vitest'
import { effectScope, nextTick, ref } from 'vue'
import BarraDeBuscaContatos from '../components/contatos/BarraDeBuscaContatos.vue'
import FormularioDeContato from '../components/contatos/FormularioDeContato.vue'
import ListaDeContatos from '../components/contatos/ListaDeContatos.vue'
import { useDebounce } from '../composables/useDebounce'
import { solicitar } from '../services/api'
import { opcoesPrimeVue } from './setupPrimeVue'

const contatoBase = {
  id: 'contato-1',
  nome: 'Ana Lima',
  email: 'ana@example.com',
  telefone: '+5519999999999',
  paisTelefone: 'BR' as const,
}

describe('gestão de contatos e formulário (PrimeVue)', () => {
  it('reutiliza o formulário na edição e envia telefone canônico atualizado', async () => {
    const tela = mount(FormularioDeContato, {
      ...opcoesPrimeVue,
      props: { inicial: contatoBase, erros: {}, salvando: false },
    })
    const inputTel = tela.get('#telefone')
    expect(inputTel.attributes('inputmode')).toBe('tel')
    expect((tela.get('#nome').element as HTMLInputElement).value).toBe(contatoBase.nome)
    await inputTel.setValue('(19) 3456-7890')
    await tela.get('form').trigger('submit')
    expect(tela.emitted('salvar')).toEqual([
      [{ ...contatoBase, telefone: '+551934567890', paisTelefone: 'BR' }],
    ])
  })

  it('preserva valores digitados ao apresentar conflito de e-mail', async () => {
    const tela = mount(FormularioDeContato, {
      ...opcoesPrimeVue,
      props: { inicial: contatoBase, erros: {}, salvando: false },
    })
    await tela.get('#nome').setValue('Ana Santos')
    await tela.setProps({ erros: { email: ['E-mail já cadastrado.'] } })
    expect((tela.get('#nome').element as HTMLInputElement).value).toBe('Ana Santos')
    expect(tela.get('#email').attributes('aria-describedby')).toBe('email-erro')
    expect(tela.get('#email-erro').text()).toBe('E-mail já cadastrado.')
  })

  it('exibe telefone mascarado na lista, iniciais e emite eventos editar/excluir', async () => {
    const tela = mount(ListaDeContatos, {
      ...opcoesPrimeVue,
      props: { contatos: [contatoBase] },
    })
    expect(tela.get('.iniciais').text()).toBe('AL')
    expect(tela.get('.telefone').text()).toBe('+55 (19) 99999-9999')
    expect(tela.get('.telefone').attributes('href')).toBe('tel:+5519999999999')

    await tela.get('button[aria-label="Editar Ana Lima"]').trigger('click')
    await tela.get('button[aria-label="Excluir Ana Lima"]').trigger('click')
    expect(tela.emitted('editar')).toEqual([[contatoBase]])
    expect(tela.emitted('excluir')).toEqual([[contatoBase]])
  })

  it('aplica debounce na busca sem disparar antes do intervalo', async () => {
    vi.useFakeTimers()
    const escopo = effectScope()
    try {
      const origem = ref('')
      const debounced = escopo.run(() => useDebounce(origem, 250))!
      origem.value = 'ana'
      await nextTick()
      expect(debounced.value).toBe('')
      vi.advanceTimersByTime(250)
      await nextTick()
      expect(debounced.value).toBe('ana')
    } finally {
      escopo.stop()
      vi.useRealTimers()
    }
  })

  it('emite busca e limpeza na barra de busca', async () => {
    const tela = mount(BarraDeBuscaContatos, {
      ...opcoesPrimeVue,
      props: { modelValue: 'ana', carregando: false },
    })
    await tela.get('form').trigger('submit')
    await tela.get('button').trigger('click')
    expect(tela.emitted('buscar')).toHaveLength(1)
    expect(tela.emitted('limpar')).toHaveLength(1)
  })

  it('aceita conclusão de cadastro 201 sem corpo', async () => {
    const requisicao = vi
      .spyOn(globalThis, 'fetch')
      .mockResolvedValueOnce(Response.json({ token: 'exemplo' }))
      .mockResolvedValueOnce(new Response(null, { status: 201 }))

    try {
      await expect(solicitar<void>('/api/cadastro/conclusoes', 'POST', {})).resolves.toBeUndefined()
    } finally {
      requisicao.mockRestore()
    }
  })
})
