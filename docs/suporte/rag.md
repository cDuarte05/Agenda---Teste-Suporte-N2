# Operação do assistente N2

A API separa três etapas. Primeiro, classifica as seções da base de conhecimento. Em seguida, seleciona até três trechos. Por fim, a Groq pode sintetizar uma orientação em português e citar os IDs recuperados. O backend confere cada ID antes de exibir a resposta. A agenda continua oferecendo os trechos se a síntese falhar.

| Configuração | Recuperação | Resposta |
|---|---|---|
| Sem chaves | Código de erro ou busca textual | Trechos da base |
| Apenas Groq | Código de erro ou busca textual | Síntese com fontes ou trechos |
| Gemini e Groq | Código de erro ou fusão de busca textual e vetorial | Síntese com fontes ou trechos |
| Apenas Gemini | Código de erro ou fusão de busca textual e vetorial | Trechos da base |

## Recuperação e privacidade

- Os artigos **KB-001 a KB-008** ficam em `docs/suporte`. Cada seção é uma unidade recuperável. Os códigos no cabeçalho têm prioridade e evitam o uso do Gemini.
- O adaptador usa `gemini-embedding-2` com 384 dimensões e o formato de consulta e documento recomendado pelo provedor. O índice em memória usa similaridade de cosseno. A fusão de rankings (RRF), adaptada do IFConnect, combina posições e limita a dois trechos por artigo na recuperação híbrida. [Guia de embeddings](https://aistudio.google.com/docs/embeddings#task-types-embeddings-2)
- O Gemini recebe artigos públicos e termos da consulta reconhecidos nos títulos, nas seções e nos aliases `Busca:`. O backend remove e-mails, telefones, URLs e padrões de credenciais antes de selecionar os termos. A Groq recebe termos filtrados e apenas os trechos recuperados. A frase de criação e a busca de contatos são tratadas na agenda autenticada.
- O cache persistente é opcional. O identificador deriva dos artigos, do modelo, da dimensão e da versão do formato. Alterações na base geram um novo artefato. O cache contém somente vetores do corpus. No Compose o diretório é `/dados/indice-ajuda`. Cache ilegível ou dimensão inválida dispara reconstrução. Falha do Gemini retorna à busca textual.

## Testar e diagnosticar

1. Com Compose sem chaves, abra **Ajuda** e consulte `EMAIL_JA_CADASTRADO`. Confira o KB-001. Pergunte como trocar o papel de parede e confira o KB-007. Use uma pergunta fora do domínio e confira a orientação de reformulação.
2. Para a avaliação externa, configure `GEMINI_API_KEY` e `GROQ_API_KEY` no servidor. As chaves são opcionais e ficam fora do repositório. Em execução direta da API, `RAG_DIRETORIO_INDICE` pode apontar para um diretório gravável.
3. No cliente da API, consulte o campo `recuperacao`, que indica `codigo`, `textual` ou `hibrida`. O campo `modo` indica `gerado`, `artigos` ou `sem-fontes`. No chat, a resposta distingue as fontes citadas dos trechos exibidos diretamente.
4. Em falhas, confira o status externo e a duração nos logs. Uma cota esgotada ou um timeout deve manter os trechos recuperados. Os logs da aplicação registram modo, quantidade de fontes e duração, sem salvar a pergunta. A API limita o número de consultas.

O repertório em `RecuperacaoRag.cs` roda localmente com exemplos fictícios. A avaliação opcional usa `RAG_AVALIAR_GEMINI=1` e `GEMINI_API_KEY` e imprime Recall@3, a proporção de perguntas em que o artigo esperado apareceu entre os três resultados. Execute `dotnet test --filter CompararRecuperacaoComGeminiReal --logger "console;verbosity=detailed"`. Compare os resultados antes de ativar a busca vetorial na demonstração pública. [Preços e uso de dados no Gemini](https://aistudio.google.com/docs/pricing#gemini-embedding-2)

## Teste pelo terminal no Windows

Com a agenda rodando pelo Compose, execute na raiz:

```powershell
pwsh -NoProfile -File scripts/testar-rag.ps1
```

O roteiro entra com a conta fictícia do Compose e imprime, para cada consulta, a recuperação, o modo de resposta, as fontes e o texto recebido. Em uma porta alternativa, passe `-BaseUrl http://localhost:18108`. Use um `.env` local ignorado pelo Git para as chaves. O Compose padrão usa SQLite e dispensa senha de banco.

Na avaliação controlada com o Gemini real, o artigo esperado apareceu entre os três primeiros em 9 de 12 casos com busca textual e em 12 de 12 com a recuperação híbrida. Consulte o roteiro de avaliação acima para reproduzir a medição.
