import type { CountryCode } from 'libphonenumber-js'

export interface DadosContato {
  nome: string
  email: string
  telefone: string
  paisTelefone?: CountryCode
}

export interface Contato extends DadosContato {
  id: string
  avatarId?: string | null
}

export interface Perfil {
  nome: string
  email: string
  telefone: string
  paisTelefone: CountryCode
  avatarId: string | null
}

export interface Preferencias {
  tema: 'claro' | 'escuro' | string
  papelDeParede: 'padrao' | 'aurora' | 'areia' | 'trama' | 'personalizado' | string
  papelDeParedeId: string | null
}

export interface Pagina {
  itens: Contato[]
  total: number
  pagina: number
  tamanho: number
}

export interface FonteDeSuporte {
  id: string
  titulo: string
  secao: string
  trecho: string
}

export interface ResultadoDeAjuda {
  resposta: string
  modo: 'artigos' | 'gerado' | 'sem-fontes'
  fontes: FonteDeSuporte[]
}

interface Problema {
  title?: string
  codigo?: string
  traceId?: string
  errors?: Record<string, string[]>
}

export class ErroDaApi extends Error {
  constructor(public status: number, public problema: Problema) {
    super(Object.values(problema.errors ?? {})[0]?.[0] ?? problema.title ?? 'Não foi possível concluir a operação.')
  }
}

export async function solicitar<T>(rota: string, metodo = 'GET', dados?: object): Promise<T> {
  const headers: Record<string, string> = {}
  if (metodo !== 'GET') {
    const respostaToken = await fetch('/api/sessao/token', { cache: 'no-store' })
    if (!respostaToken.ok) throw new ErroDaApi(respostaToken.status, {})
    headers['X-CSRF-TOKEN'] = (await respostaToken.json()).token
  }
  if (dados && !(dados instanceof FormData)) {
    headers['Content-Type'] = 'application/json'
  }

  const resposta = await fetch(rota, {
    method: metodo,
    headers,
    body: dados instanceof FormData ? dados : dados && JSON.stringify(dados),
  })
  if (!resposta.ok) {
    const problema = await resposta.json().catch(() => ({}))
    throw new ErroDaApi(resposta.status, problema)
  }
  const corpo = await resposta.text()
  return corpo ? (JSON.parse(corpo) as T) : (undefined as T)
}
