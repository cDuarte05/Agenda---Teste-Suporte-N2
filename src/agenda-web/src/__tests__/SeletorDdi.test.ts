import { flushPromises, mount } from '@vue/test-utils'
import Select from 'primevue/select'
import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import SeletorDdi from '../components/telefone/SeletorDdi.vue'
import { configurarMatchMedia, opcoesPrimeVue } from './setupPrimeVue'

describe('SeletorDdi (PrimeVue)', () => {
  beforeEach(() => {
    configurarMatchMedia(false)
  })

  afterEach(() => {
    document.body.innerHTML = ''
  })

  it('abre popover em desktop, busca por DDI inequívoco e seleciona automaticamente', async () => {
    const wrapper = mount(SeletorDdi, {
      attachTo: document.body,
      ...opcoesPrimeVue,
      props: { pais: 'BR' },
    })

    await wrapper.get('button[aria-haspopup="dialog"]').trigger('click')
    await flushPromises()

    const busca = document.body.querySelector('input[type="search"]') as HTMLInputElement
    expect(busca).not.toBeNull()
    busca.value = '351'
    busca.dispatchEvent(new Event('input', { bubbles: true }))
    await flushPromises()

    expect(wrapper.emitted('selecionar')).toEqual([['PT']])
    wrapper.unmount()
  })

  it('mantém opções visíveis em DDI compartilhado (+1) sem auto-selecionar', async () => {
    const wrapper = mount(SeletorDdi, {
      attachTo: document.body,
      ...opcoesPrimeVue,
      props: { pais: 'BR' },
    })

    await wrapper.get('button[aria-haspopup="dialog"]').trigger('click')
    await flushPromises()

    const busca = document.body.querySelector('input[type="search"]') as HTMLInputElement
    busca.value = '1'
    busca.dispatchEvent(new Event('input', { bubbles: true }))
    await flushPromises()

    expect(wrapper.emitted('selecionar')).toBeUndefined()
    const textoLista = document.body.querySelector('.lista-ddi')?.textContent ?? ''
    expect(textoLista).toContain('Estados Unidos')
    expect(textoLista).toContain('Canadá')
    wrapper.unmount()
  })

  it('busca país sem acento e ordena por DDI usando PrimeVue Select', async () => {
    const wrapper = mount(SeletorDdi, {
      attachTo: document.body,
      ...opcoesPrimeVue,
      props: { pais: 'BR' },
    })

    await wrapper.get('button[aria-haspopup="dialog"]').trigger('click')
    await flushPromises()

    wrapper.findComponent(Select).vm.$emit('update:modelValue', 'ddi')
    await flushPromises()

    const busca = document.body.querySelector('input[type="search"]') as HTMLInputElement
    busca.value = 'japao'
    busca.dispatchEvent(new Event('input', { bubbles: true }))
    await flushPromises()

    expect(document.body.querySelector('.lista-ddi')?.textContent).toContain('Japão')
    wrapper.unmount()
  })

  it('fecha com Escape e restaura foco ao botão disparador', async () => {
    const wrapper = mount(SeletorDdi, {
      attachTo: document.body,
      ...opcoesPrimeVue,
      props: { pais: 'BR' },
    })

    const gatilho = wrapper.get('button[aria-haspopup="dialog"]')
    await gatilho.trigger('click')
    await flushPromises()

    const dialog = document.body.querySelector('[role="dialog"]') as HTMLElement
    expect(dialog).not.toBeNull()
    dialog.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }))
    await flushPromises()

    expect(document.body.querySelector('.lista-ddi')).toBeNull()
    expect(document.activeElement).toBe(gatilho.element)
    wrapper.unmount()
  })
})
