import { describe, expect, it } from 'vitest'
import {
  apenasDigitos,
  deTelefone,
  exibirTelefone,
  formatarTelefone,
  limiteNacional,
  telefoneCanonico,
} from '../utils/telefone'

describe('utilitários de telefone e máscara', () => {
  it('aplica máscara brasileira para 11 e 10 dígitos', () => {
    expect(formatarTelefone({ paisIso: 'BR', numeroNacional: '19999999999' })).toBe('(19) 99999-9999')
    expect(formatarTelefone({ paisIso: 'BR', numeroNacional: '1934567890' })).toBe('(19) 3456-7890')
  })

  it('formata exibição de contatos já cadastrados com DDI e máscara', () => {
    expect(exibirTelefone('+5519999999999', 'BR')).toBe('+55 (19) 99999-9999')
    expect(exibirTelefone('+551934567890', 'BR')).toBe('+55 (19) 3456-7890')
    expect(exibirTelefone('+351912345678', 'PT')).toBe('+351 912 345 678')
  })

  it('remove caracteres não numéricos e preserva limite nacional', () => {
    expect(apenasDigitos('(19) 9a9b9-9999')).toBe('199999999')
    expect(limiteNacional('BR')).toBe(11)
  })

  it('converte para número canônico E.164 e extrai país corretamente', () => {
    expect(telefoneCanonico({ paisIso: 'BR', numeroNacional: '19999999999' })).toBe('+5519999999999')
    expect(deTelefone('+351912345678', 'BR')).toEqual({
      paisIso: 'PT',
      numeroNacional: '912345678',
    })
  })
})
