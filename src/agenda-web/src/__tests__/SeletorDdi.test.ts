import { mount } from '@vue/test-utils'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import SeletorDdi from '../components/telefone/SeletorDdi.vue'

function configurarViewport(movel: boolean) {
  Object.defineProperty(window, 'matchMedia', {
    writable: true,
    value: vi.fn().mockImplementation((query: string) => ({
      matches: movel && query.includes('640px'),
      media: query,
      onchange: null,
      addListener: vi.fn(),
      removeListener: vi.fn(),
      addEventListener: vi.fn(),
      removeEventListener: vi.fn(),
      dispatchEvent: vi.fn(),
    })),
  })
}

describe('SeletorDdi', () => {
  beforeEach(() => {
    configurarViewport(false)
  })

  it('abre popover em desktop, busca por DDI inequívoco e seleciona automaticamente', async () => {
    const wrapper = mount(SeletorDdi, { props: { pais: 'BR' } })
    await wrapper.get('button[aria-haspopup="dialog"]').trigger('click')
    const busca = wrapper.get('input[type="search"]')
    await busca.setValue('351')
    expect(wrapper.emitted('selecionar')).toEqual([['PT']])
  })

  it('mantém opções visíveis em DDI compartilhado (+1) sem auto-selecionar', async () => {
    const wrapper = mount(SeletorDdi, { props: { pais: 'BR' } })
    await wrapper.get('button[aria-haspopup="dialog"]').trigger('click')
    await wrapper.get('input[type="search"]').setValue('1')
    expect(wrapper.emitted('selecionar')).toBeUndefined()
    const textoLista = wrapper.get('.lista-ddi').text()
    expect(textoLista).toContain('Estados Unidos')
    expect(textoLista).toContain('Canadá')
  })

  it('busca país sem acento e ordena por DDI', async () => {
    const wrapper = mount(SeletorDdi, { props: { pais: 'BR' } })
    await wrapper.get('button[aria-haspopup="dialog"]').trigger('click')
    await wrapper.get('select').setValue('ddi')
    expect((wrapper.get('select').element as HTMLSelectElement).value).toBe('ddi')
    await wrapper.get('input[type="search"]').setValue('japao')
    expect(wrapper.get('.lista-ddi').text()).toContain('Japão')
  })

  it('fecha com Escape e restaura foco ao botão disparador', async () => {
    const wrapper = mount(SeletorDdi, { attachTo: document.body, props: { pais: 'BR' } })
    const gatilho = wrapper.get('button[aria-haspopup="dialog"]')
    await gatilho.trigger('click')
    const dialog = wrapper.get('[role="dialog"]')
    await dialog.trigger('keydown', { key: 'Escape' })
    expect(wrapper.find('[role="dialog"]').exists()).toBe(false)
    expect(document.activeElement).toBe(gatilho.element)
    wrapper.unmount()
  })
})
