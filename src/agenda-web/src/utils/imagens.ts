export type UsoDaImagem = 'avatar' | 'papel'

export const limitesDaImagem = {
  avatar: { dimensao: 256, bytes: 50_000 },
  papel: { dimensao: 1280, bytes: 150_000 },
}

export async function comprimirImagem(arquivo: File, uso: UsoDaImagem): Promise<File> {
  if (arquivo.size > 15_000_000 || !/^image\/(jpeg|png|webp)$/.test(arquivo.type)) {
    throw new Error('Escolha uma imagem JPEG, PNG ou WebP de até 15 MB.')
  }

  const limite = limitesDaImagem[uso]
  const imagem = await createImageBitmap(arquivo).catch(() => {
    throw new Error('Não foi possível ler esta imagem.')
  })

  try {
    const tela = document.createElement('canvas')
    const contexto = tela.getContext('2d')
    if (!contexto) throw new Error('O navegador não conseguiu preparar a imagem.')

    let escala = Math.min(1, limite.dimensao / Math.max(imagem.width, imagem.height))
    for (let tentativa = 0; tentativa < 8; tentativa++) {
      tela.width = Math.max(1, Math.round(imagem.width * escala))
      tela.height = Math.max(1, Math.round(imagem.height * escala))
      contexto.fillStyle = '#ffffff'
      contexto.fillRect(0, 0, tela.width, tela.height)
      contexto.drawImage(imagem, 0, 0, tela.width, tela.height)

      for (const qualidade of [0.75, 0.64, 0.52]) {
        const codificar = (tipo: string) =>
          new Promise<Blob | null>(resolver => tela.toBlob(resolver, tipo, qualidade))
        let blob = await codificar('image/webp')
        if (blob?.type !== 'image/webp') blob = await codificar('image/jpeg')
        if (blob && blob.size <= limite.bytes && ['image/webp', 'image/jpeg'].includes(blob.type)) {
          return new File([blob], blob.type === 'image/webp' ? 'imagem.webp' : 'imagem.jpg', {
            type: blob.type,
          })
        }
      }
      escala *= 0.8
    }
    throw new Error('Não foi possível reduzir a imagem ao tamanho necessário.')
  } finally {
    imagem.close()
  }
}

export function urlDaMidia(id: string) {
  return '/api/midias/' + encodeURIComponent(id)
}

export function formatarTamanhoKb(bytes: number) {
  return `${Math.max(1, Math.round(bytes / 1024))} KB`
}
