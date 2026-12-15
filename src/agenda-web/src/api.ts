import type { CountryCode } from 'libphonenumber-js'

export interface DadosContato {
  nome: string
  email: string
  telefone: string
  paisTelefone?: CountryCode
}

export interface Contato extends DadosContato {
  id: string
}

export interface Pagina {
  itens: Contato[]
  total: number
  pagina: number
  tamanho: number
}

interface Problema {
  title?: string
  codigo?: string
  traceId?: string
  errors?: Record<string, string[]>
}

export class ErroDaApi extends Error {
  constructor(public status: number, public problema: Problema) {
    super(problema.title ?? 'Não foi possível concluir a operação.')
  }
}

export async function solicitar<T>(rota: string, metodo = 'GET', dados?: object): Promise<T> {
  const headers: Record<string, string> = {}
  if (metodo !== 'GET') {
    const resposta = await fetch('/api/sessao/token', { cache: 'no-store' })
    if (!resposta.ok) throw new ErroDaApi(resposta.status, {})
    headers['X-CSRF-TOKEN'] = (await resposta.json()).token
  }
  if (dados) headers['Content-Type'] = 'application/json'

  const resposta = await fetch(rota, { method: metodo, headers, body: dados && JSON.stringify(dados) })
  if (!resposta.ok) {
    const problema = await resposta.json().catch(() => ({}))
    throw new ErroDaApi(resposta.status, problema)
  }
  const corpo = await resposta.text()
  return corpo ? JSON.parse(corpo) as T : undefined as T
}
