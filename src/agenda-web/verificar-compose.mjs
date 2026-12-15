import assert from 'node:assert/strict'
import { randomUUID } from 'node:crypto'
import { setTimeout as esperar } from 'node:timers/promises'
import { chromium } from 'playwright-core'

const endereco = process.env.AGENDA_URL ?? 'http://localhost:8080'
const caixa = process.env.MAILPIT_URL ?? 'http://localhost:8025'
const email = process.env.EMAIL_DE_VERIFICACAO ?? 'verificacao-' + randomUUID() + '@example.com'
const senha = 'Agenda-Verificada!123'
const senhaAtualizada = 'Agenda-Reiniciada!456'
const navegador = await chromium.launch(process.env.CHROME_LOCAL ? { channel: 'chrome' } : {})
const pagina = await navegador.newPage({ viewport: { width: 375, height: 800 } })

async function verificarLargura() {
  await pagina.evaluate(async () => {
    const transicoes = document.getAnimations().filter(animacao => animacao.effect?.getTiming().iterations !== Infinity)
    await Promise.allSettled(transicoes.map(animacao => animacao.finished))
  })
  assert.ok(await pagina.evaluate(() => document.documentElement.scrollWidth <= innerWidth))
  const alturas = await pagina.locator('button:visible, input:visible, select:visible').evaluateAll(
    elementos => elementos.map(elemento => elemento.getBoundingClientRect().height),
  )
  assert.ok(alturas.every(altura => altura >= 44 - 0.1), 'Controle menor que 44 px: ' + alturas.join(','))
}

async function verificarContraste(controle, pseudo = null) {
  const contraste = await controle.evaluate((elemento, seletor) => {
    const estilo = getComputedStyle(seletor ? elemento : elemento.closest('.p-select') ?? elemento, seletor)
    const luminancia = (cor) => {
      const canais = cor.match(/[\d.]+/g).slice(0, 3).map(n => {
        const valor = Number(n) / 255
        return valor <= 0.04045 ? valor / 12.92 : ((valor + 0.055) / 1.055) ** 2.4
      })
      return 0.2126 * canais[0] + 0.7152 * canais[1] + 0.0722 * canais[2]
    }
    const fundo = luminancia(estilo.backgroundColor)
    const texto = luminancia(estilo.color)
    return (Math.max(fundo, texto) + 0.05) / (Math.min(fundo, texto) + 0.05)
  }, pseudo)
  assert.ok(contraste >= 4.5, 'Contraste insuficiente: ' + contraste)
}

async function obterLink(destinatario, padrao = /https?:\/\/[^\s]+#token=[\w-]+/, assunto = 'Verifique seu e-mail') {
  for (let tentativa = 0; tentativa < 20; tentativa++) {
    const resposta = await fetch(caixa + '/api/v1/messages')
    const resultado = await resposta.json()
    const resumo = resultado.messages?.find(mensagem => mensagem.Subject.startsWith(assunto) && mensagem.To.some(contato => contato.Address === destinatario))
    if (resumo) {
      const mensagem = await (await fetch(caixa + '/api/v1/message/' + resumo.ID)).json()
      const link = mensagem.Text.match(padrao)?.[0]
      assert.ok(link, 'O link precisa estar presente no e-mail enviado por SMTP.')
      return link
    }
    await esperar(500)
  }
  throw new Error('Mensagem de cadastro não encontrada na caixa SMTP.')
}

try {
  if (process.argv.includes('--apos-reinicio')) {
    await pagina.goto(endereco)
    await pagina.getByLabel('E-mail', { exact: true }).fill(email)
    await pagina.getByLabel('Senha', { exact: true }).fill(senhaAtualizada)
    await pagina.getByRole('button', { name: 'Entrar', exact: true }).click()
    await pagina.locator('.tema-escuro.fundo-personalizado').waitFor()
    await pagina.getByText('Contato verificado', { exact: true }).waitFor()
    const avatar = await pagina.locator('.iniciais img').getAttribute('src')
    assert.ok(avatar?.startsWith('/api/midias/'))
    assert.equal((await pagina.request.get(new URL(avatar, endereco).href)).status(), 200)
    console.log('Após o reinício: contatos, avatar, tema, fundo e nova senha preservados.')
  } else {
    await pagina.goto(endereco)
    assert.equal(await pagina.title(), 'Agenda telefônica')
    await pagina.getByRole('button', { name: 'Criar conta' }).click()
    await verificarLargura()
    await pagina.getByLabel('E-mail', { exact: true }).fill(email)
    await pagina.getByRole('button', { name: 'Enviar link de verificação' }).click()
    await pagina.getByLabel('Código de verificação').waitFor()
    const link = await obterLink(email)
    await pagina.goto(link)
    await pagina.getByLabel('E-mail verificado').waitFor()
    assert.equal(await pagina.getByLabel('E-mail verificado').inputValue(), email)
    assert.equal(await pagina.getByLabel('E-mail verificado').getAttribute('readonly'), '')
    assert.equal(new URL(pagina.url()).hash, '')
    await pagina.getByLabel('Nome', { exact: true }).fill('Pessoa de teste')
    await pagina.getByLabel('Senha', { exact: true }).fill(senha)
    await pagina.getByRole('button', { name: /Selecionar DDI/ }).click()
    const busca = pagina.getByRole('searchbox', { name: 'Buscar país ou DDI' })
    await pagina.getByRole('button', { name: 'Portugal +351' }).scrollIntoViewIfNeeded()
    assert.ok(await pagina.locator('.lista-ddi').evaluate(lista => lista.scrollTop > 0))
    await busca.fill('1')
    await pagina.getByRole('button', { name: /Canadá/ }).waitFor()
    await pagina.getByRole('button', { name: /Estados Unidos/ }).waitFor()
    await busca.fill('351')
    await pagina.getByRole('button', { name: /Selecionar DDI. Atual: Portugal/ }).waitFor()
    await verificarLargura()
    await pagina.getByRole('button', { name: 'Portugal +351' }).click()
    await pagina.getByLabel('Telefone', { exact: true }).fill('912a345678')
    assert.doesNotMatch(await pagina.getByLabel('Telefone', { exact: true }).inputValue(), /[a-z]/i)
    await pagina.getByRole('button', { name: 'Concluir cadastro' }).click()
    await pagina.getByText('Conta criada. Entre com sua senha.').waitFor()
    await pagina.getByLabel('Senha').fill(senha)
    await pagina.getByRole('button', { name: 'Entrar', exact: true }).click()
    await pagina.getByRole('button', { name: 'Novo contato', exact: true }).waitFor()
    const bolha = pagina.getByRole('button', { name: 'Abrir chat de ajuda' })
    await bolha.click()
    const entradaChat = pagina.getByLabel('Digite sua dúvida sobre a agenda')
    await entradaChat.fill('Meu link de cadastro expirou')
    await entradaChat.press('Enter')
    await pagina.getByText(/KB-002.*Solicitar um novo link/).waitFor()
    await pagina.getByText('Trechos da base de suporte', { exact: true }).waitFor()
    await entradaChat.fill('Qual é a capital do Canadá?')
    await entradaChat.press('Enter')
    await pagina.getByText(/Não encontrei um artigo relacionado/).waitFor()
    await entradaChat.fill('Adicione Contato verificado com número (11) 98765-4321 e e-mail contato@example.com')
    await entradaChat.press('Enter')
    await pagina.getByText('Revise os campos antes de salvar.').waitFor()
    assert.equal(await pagina.getByLabel('Nome', { exact: true }).inputValue(), 'Contato verificado')
    assert.equal(await pagina.getByLabel('E-mail', { exact: true }).inputValue(), 'contato@example.com')
    assert.equal(await pagina.getByLabel('Telefone', { exact: true }).inputValue(), '(11) 98765-4321')
    await pagina.getByLabel('Telefone', { exact: true }).fill('1134567890')
    assert.equal(await pagina.getByLabel('Telefone', { exact: true }).inputValue(), '(11) 3456-7890')
    await pagina.getByLabel('Telefone', { exact: true }).fill('11987654321')
    assert.equal(await pagina.getByLabel('Telefone', { exact: true }).inputValue(), '(11) 98765-4321')
    await pagina.getByRole('button', { name: 'Salvar contato' }).click()
    await pagina.getByText('Contato verificado', { exact: true }).waitFor()
    for (const width of [360, 375, 430, 1024]) {
      await pagina.setViewportSize({ width, height: 800 })
      await verificarLargura()
  }
    await pagina.getByRole('button', { name: 'Editar Contato verificado' }).click()
    const seletorDesktop = pagina.getByRole('button', { name: /Selecionar DDI/ })
    const salvar = pagina.getByRole('button', { name: 'Salvar contato' })
    const posicaoOriginal = await salvar.evaluate(botao => botao.offsetTop)
    await seletorDesktop.click()
    const buscaDesktop = pagina.getByRole('searchbox', { name: 'Buscar país ou DDI' })
    await pagina.getByRole('dialog', { name: 'País e DDI' }).waitFor()
    assert.equal(await salvar.evaluate(botao => botao.offsetTop), posicaoOriginal,
      'O pop-up deve abrir sem deslocar a ação de salvar.')
    await buscaDesktop.press('Escape')
    await buscaDesktop.waitFor({ state: 'hidden' })
    assert.equal(await seletorDesktop.evaluate(botao => document.activeElement === botao), true)
    await seletorDesktop.press('Enter')
    await pagina.getByRole('searchbox', { name: 'Buscar país ou DDI' }).fill('portugal')
    await pagina.getByRole('button', { name: 'Portugal +351' }).click()
    await pagina.getByLabel('Telefone', { exact: true }).fill('912345678')
    await pagina.getByRole('button', { name: 'Salvar contato' }).click()
    await pagina.locator('a[href="tel:+351912345678"]').waitFor()
    assert.match(await pagina.locator('a[href="tel:+351912345678"]').innerText(), /^\+351 /)

    await pagina.getByRole('button', { name: 'Meu Perfil' }).click()
    await pagina.getByRole('heading', { name: 'Meu Perfil' }).waitFor()
    await pagina.getByLabel('Nome', { exact: true }).fill('Perfil verificado')
    await pagina.getByRole('button', { name: 'Salvar perfil' }).click()
    await pagina.getByText('Perfil atualizado.', { exact: true }).waitFor()
    const base64 = await pagina.evaluate(() => {
      const tela = document.createElement('canvas')
      tela.width = 1700
      tela.height = 1300
      const desenho = tela.getContext('2d')
      desenho.fillStyle = '#204f3e'
      desenho.fillRect(0, 0, tela.width, tela.height)
      return tela.toDataURL('image/png').split(',')[1]
    })
    const arquivo = { name: 'original.png', mimeType: 'image/png', buffer: Buffer.from(base64, 'base64') }
    await pagina.getByLabel('Foto de perfil').setInputFiles(arquivo)
    await pagina.getByText('Imagem salva.', { exact: true }).waitFor()
    await pagina.getByLabel('Imagem de fundo personalizada').setInputFiles(arquivo)
    await pagina.locator('.aplicacao.fundo-personalizado').waitFor()
    await pagina.getByRole('combobox', { name: 'Tema', exact: true }).click()
    await pagina.getByRole('option', { name: 'Escuro', exact: true }).click()
    await pagina.getByRole('button', { name: 'Salvar aparência' }).click()
    await pagina.locator('.aplicacao.tema-escuro').waitFor()
    await pagina.getByRole('button', { name: 'Contatos', exact: true }).click()
    await pagina.getByRole('button', { name: 'Editar Contato verificado' }).click()
    await pagina.getByRole('button', { name: /Selecionar DDI/ }).click()
    const ordem = pagina.getByRole('combobox', { name: 'Ordenar por' })
    await verificarContraste(ordem)
    await ordem.click()
    await pagina.getByRole('option', { name: /DDI/i }).click()
    assert.match(await ordem.innerText(), /DDI/i)
    await pagina.getByRole('searchbox', { name: 'Buscar país ou DDI' }).press('Escape')
    await pagina.getByRole('dialog', { name: 'País e DDI' }).waitFor({ state: 'hidden' })
    await verificarContraste(pagina.getByLabel('Foto do contato (opcional)'), '::file-selector-button')
    await pagina.getByLabel('Foto do contato (opcional)').setInputFiles(arquivo)
    await pagina.locator('img[alt="Prévia"]').waitFor()
    await pagina.getByRole('button', { name: 'Salvar contato' }).click()
    await pagina.locator('.iniciais img').waitFor()
    await pagina.getByRole('button', { name: 'Sair' }).click()
    await pagina.getByLabel('E-mail', { exact: true }).fill(email)
    await pagina.getByLabel('Senha', { exact: true }).fill(senha)
    await pagina.getByRole('button', { name: 'Entrar', exact: true }).click()
    await pagina.locator('.tema-escuro.fundo-personalizado').waitFor()
    await pagina.getByText('Contato verificado', { exact: true }).waitFor()
    await pagina.getByRole('button', { name: 'Meu Perfil' }).click()
    assert.equal(await pagina.getByLabel('Nome', { exact: true }).inputValue(), 'Perfil verificado')
    await verificarContraste(pagina.getByRole('combobox', { name: 'Tema', exact: true }))
    await verificarContraste(pagina.getByRole('combobox', { name: 'Papel de parede', exact: true }))
    await pagina.setViewportSize({ width: 375, height: 800 })
    await verificarLargura()
    await pagina.getByRole('button', { name: /Selecionar DDI/ }).click()
    await verificarContraste(pagina.getByRole('combobox', { name: 'Ordenar por' }))
    await pagina.getByRole('searchbox', { name: 'Buscar país ou DDI' }).press('Escape')
    await pagina.getByLabel('Senha atual', { exact: true }).fill(senha)
    await pagina.getByLabel('Nova senha', { exact: true }).fill(senhaAtualizada)
    await pagina.getByRole('button', { name: 'Alterar senha' }).click()
    await pagina.getByText('Senha atualizada.', { exact: true }).waitFor()

    const segundoEmail = 'codigo-' + randomUUID() + '@example.com'
    await pagina.getByRole('button', { name: 'Sair' }).click()
    await pagina.getByRole('button', { name: 'Criar conta' }).click()
    await pagina.getByLabel('E-mail', { exact: true }).fill(segundoEmail)
    await pagina.getByRole('button', { name: 'Enviar link de verificação' }).click()
    const segundoLink = await obterLink(segundoEmail)
    const token = new URLSearchParams(new URL(segundoLink).hash.slice(1)).get('token')
    await pagina.getByLabel('Código de verificação').fill(token)
    await pagina.getByRole('button', { name: 'Verificar e-mail' }).click()
    assert.equal(await pagina.getByLabel('E-mail verificado').inputValue(), segundoEmail)
    await pagina.getByLabel('Nome', { exact: true }).fill('Conta de recuperação')
    await pagina.getByLabel('Senha', { exact: true }).fill(senha)
    await pagina.getByLabel('Telefone', { exact: true }).fill('11987654321')
    await pagina.getByRole('button', { name: 'Concluir cadastro' }).click()
    await pagina.getByText('Conta criada. Entre com sua senha.').waitFor()
    await pagina.getByText('Esqueci minha senha', { exact: true }).click()
    await pagina.getByLabel('E-mail da conta', { exact: true }).fill(segundoEmail)
    await pagina.getByRole('button', { name: 'Enviar instruções', exact: true }).click()
    const linkReset = await obterLink(segundoEmail, /https?:\/\/[^\s]+\/reset-password\?token=[\w-]+/, 'Redefinir senha')
    await pagina.goto(linkReset)
    await pagina.getByLabel('Nova senha', { exact: true }).fill(senhaAtualizada)
    await pagina.getByLabel('Confirmar nova senha', { exact: true }).fill(senhaAtualizada)
    await pagina.getByRole('button', { name: 'Salvar nova senha', exact: true }).click()
    await pagina.getByLabel('E-mail', { exact: true }).fill(segundoEmail)
    await pagina.getByLabel('Senha', { exact: true }).fill(senhaAtualizada)
    await pagina.getByRole('button', { name: 'Entrar', exact: true }).click()
    await pagina.getByRole('button', { name: 'Novo contato', exact: true }).waitFor()
    console.log('Compose verificado: fila, cadastro, recuperação de senha, perfil, mídia, DDI e layout.')
  }
} finally {
  await navegador.close()
}
