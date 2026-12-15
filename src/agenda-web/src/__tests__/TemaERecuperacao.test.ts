import { flushPromises, mount } from '@vue/test-utils'
import { describe, expect, it, vi } from 'vitest'
import { nextTick } from 'vue'
import RecuperarSenha from '../components/auth/RecuperarSenha.vue'
import { useTema } from '../composables/useTema'
import { opcoesPrimeVue } from './setupPrimeVue'

describe('tema escuro e fluxo de recuperação de senha (PrimeVue)', () => {
  it('sincroniza classe tema-escuro e color-scheme no root e limpa ao sair', async () => {
    const { aplicarPreferencias, limparPreferencias } = useTema()
    aplicarPreferencias({ tema: 'escuro', papelDeParede: 'aurora', papelDeParedeId: null })
    await nextTick()
    expect(document.documentElement.classList.contains('tema-escuro')).toBe(true)
    expect(document.documentElement.style.colorScheme).toBe('dark')

    limparPreferencias()
    await nextTick()
    expect(document.documentElement.classList.contains('tema-escuro')).toBe(false)
    expect(document.documentElement.style.colorScheme).toBe('light')
  })

  it('percorre solicitação, validação e redefinição de senha', async () => {
    const fetchSpy = vi
      .spyOn(globalThis, 'fetch')
      .mockResolvedValueOnce(Response.json({ token: 'csrf-1' }))
      .mockResolvedValueOnce(Response.json({ mensagem: 'Instruções enviadas.' }, { status: 202 }))
      .mockResolvedValueOnce(Response.json({ token: 'csrf-2' }))
      .mockResolvedValueOnce(Response.json({ emailMascarado: 'an***@example.com' }))
      .mockResolvedValueOnce(Response.json({ token: 'csrf-3' }))
      .mockResolvedValueOnce(Response.json({ mensagem: 'Senha redefinida.' }))

    try {
      const tela = mount(RecuperarSenha, { ...opcoesPrimeVue })
      await tela.get('#recuperacao-email').setValue('ana@example.com')
      await tela.get('form').trigger('submit')
      await flushPromises()

      await tela.get('#recuperacao-token').setValue('token-valido')
      await tela.get('form').trigger('submit')
      await flushPromises()
      expect((tela.get('#recuperacao-conta').element as HTMLInputElement).value).toBe('an***@example.com')

      await tela.get('#recuperacao-nova-senha').setValue('SenhaForte!2026')
      await tela.get('#recuperacao-confirmar-senha').setValue('SenhaForte!2026')
      await tela.get('form').trigger('submit')
      await flushPromises()

      expect(tela.emitted('concluiu')).toHaveLength(1)
    } finally {
      fetchSpy.mockRestore()
    }
  })
})
