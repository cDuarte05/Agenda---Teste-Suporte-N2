import {
  AsYouType,
  getCountries,
  getCountryCallingCode,
  parsePhoneNumberFromString,
  validatePhoneNumberLength,
  type CountryCode,
} from 'libphonenumber-js/max'

export interface NumeroDeTelefone {
  paisIso: CountryCode
  numeroNacional: string
}

const nomes = new Intl.DisplayNames(['pt-BR'], { type: 'region' })

export const paises = getCountries()
  .map(iso => ({
    iso,
    nome: nomes.of(iso) ?? iso,
    ddi: getCountryCallingCode(iso),
    bandeira: String.fromCodePoint(...Array.from(iso, letra => letra.charCodeAt(0) + 127397)),
  }))
  .sort((a, b) => a.nome.localeCompare(b.nome, 'pt-BR'))

export const apenasDigitos = (texto: string) => texto.replace(/[^0-9]/g, '')

export function limiteNacional(pais: CountryCode) {
  const limite = 15 - getCountryCallingCode(pais).length
  for (let quantidade = limite; quantidade > 0; quantidade--) {
    const resultado = validatePhoneNumberLength('2'.repeat(quantidade), pais)
    if (resultado !== 'TOO_LONG' && resultado !== 'INVALID_LENGTH') return quantidade
  }
  return limite
}

// Aplica máscara progressiva brasileira (10 ou 11 dígitos) ou formatação internacional via libphonenumber.
export function formatarTelefone(valor: NumeroDeTelefone) {
  const { paisIso, numeroNacional: digitos } = valor
  if (paisIso !== 'BR') return new AsYouType(paisIso).input(digitos)
  if (digitos.length < 3) return digitos ? '(' + digitos : ''
  const corte = digitos.length === 11 ? 7 : 6
  const restante = digitos.slice(corte)
  return '(' + digitos.slice(0, 2) + ') ' + digitos.slice(2, corte) + (restante ? '-' + restante : '')
}

export function deTelefone(telefone: string, pais: CountryCode = 'BR'): NumeroDeTelefone {
  const numero = parsePhoneNumberFromString(telefone, pais)
  const paisDetectado = numero?.country ?? pais
  const digitos = apenasDigitos(telefone)
  const ddi = getCountryCallingCode(paisDetectado)
  return {
    paisIso: paisDetectado,
    numeroNacional:
      numero?.nationalNumber ??
      (telefone.startsWith('+') && digitos.startsWith(ddi) ? digitos.slice(ddi.length) : digitos),
  }
}

export function telefoneCanonico(valor: NumeroDeTelefone) {
  const numero = parsePhoneNumberFromString(valor.numeroNacional, valor.paisIso)
  return numero?.number ?? '+' + getCountryCallingCode(valor.paisIso) + valor.numeroNacional
}

export function exibirTelefone(telefone: string, pais: CountryCode = 'BR') {
  if (!telefone) return ''
  const valor = deTelefone(telefone, pais)
  return '+' + getCountryCallingCode(valor.paisIso) + ' ' + formatarTelefone(valor)
}
