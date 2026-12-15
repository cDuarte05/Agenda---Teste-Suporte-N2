# Agenda telefônica

[Abrir a agenda publicada](https://agenda-teste-suporte-n2-production.up.railway.app/) · [Publicação com Railway, Supabase e Brevo](docs/publicacao.md)

Agenda telefônica para o desafio técnico de Suporte N2. Cada usuário pode cadastrar, buscar, editar e excluir seus contatos. O projeto também demonstra como investigar uma falha de cadastro e preparar um repasse ao N3.

**Estado atual** — CRUD de contatos com Vue, PrimeVue, SQLite, Swagger, registro por e-mail e telefone internacional. A aplicação e a caixa de demonstração sobem com Docker Compose.

## Avaliar a API

Com o SDK .NET 10, inicie o perfil local de demonstração.

```cmd
dotnet run --project src/Agenda.Api --no-launch-profile -- --Demonstracao=true --urls=http://localhost:8080
```

Abra `http://localhost:8080/swagger`. Em `POST /api/sessao/entrar`, use `analista@example.com` ou `revisor@example.com`, ambas com a senha fictícia `Agenda-N2!2026`. Depois, execute as rotas de contatos na mesma página. A interface do Swagger solicita o token antiforgery para operações de escrita.

```cmd
dotnet test --collect "XPlat Code Coverage"
```

Os testes usam SQLite temporário e aplicam as mesmas migrations da API. O relatório Cobertura fica em `testes/Agenda.Testes/TestResults`.

## Executar a agenda

Com Docker Compose ativo, execute na raiz do repositório e abra `http://localhost:8080`.

```cmd
docker compose up --build
```

Entre com `analista@example.com` ou `revisor@example.com`, ambas com a senha fictícia `Agenda-N2!2026`. O Compose configura um volume nomeado para preservar a agenda após reiniciar e mantém a porta acessível pela máquina local.

Para criar uma conta, clique em **Criar conta**, informe um endereço fictício como `pessoa@example.com` e abra a caixa [Mailpit](http://localhost:8025). Abra o link do e-mail ou cole o código no formulário. Após a verificação, informe nome, senha e telefone. O link é de uso único e expira em 30 minutos.

Para enviar e-mail real com MailKit, copie `.env.example` para `.env` e configure `SMTP_HOST`, `SMTP_PORT`, `SMTP_USER`, `SMTP_PASS`, `SMTP_FROM`, `SMTP_SECURITY` e `APP_BASE_URL`. Na publicação atual, o Railway usa a API HTTPS do Brevo. Consulte o guia acima para configurar o remetente, os segredos e a URL de cadastro. Para o Compose padrão, mantenha os valores locais do exemplo. Guarde as credenciais no ambiente do servidor.

Em **Meu Perfil**, edite seus dados e senha, escolha um tema ou papel de parede e envie uma foto. As preferências e imagens pertencem à conta autenticada. Avatares são comprimidos no navegador a até 256 px e 50 KB. Fundos personalizados usam até 1280 px e 150 KB. A agenda formata números já cadastrados na lista e preserva o número canônico ao chamar.

O fluxo automatizado com Compose em execução pode ser repetido em `src/agenda-web`: rode `npm ci`, `npx playwright-core install chromium` e `node verificar-compose.mjs`.

Para desenvolver a interface localmente, inicie a API pelo comando acima. Em outro terminal, execute `npm ci` e `npm run dev` em `src/agenda-web`. Abra `http://localhost:5173`. Na mesma pasta, `npm test` executa os testes de componentes e `npm run build` verifica a tipagem e gera o build.

## Documentação

- [Arquitetura, contrato e decisões](docs/arquitetura.md)
- [Especificação formal](spec.md), [plano de implementação](plan.md) e [tarefas](tasks.md)
- [Matriz do desafio e casos de uso](docs/aceite.md)
- [Procedimento N2 para e-mail duplicado](docs/suporte/kb-001-email-duplicado.md)

## Convenções de contribuição

Usar português nos nomes de domínio, componentes, rotas de negócio, mensagens, testes e documentação. Escrever identificadores sem acentos e manter os nomes impostos pelos frameworks. Preferir funções com uma responsabilidade, nomes que expressem intenção e comentários pontuais para explicar decisões incomuns.

Usar Conventional Commits com mensagens em português. O tipo padronizado para uma nova função é `feat`.

| Tipo | Exemplo |
|---|---|
| `feat` | `feat(contatos): permitir edição de telefone` |
| `fix` | `fix(contatos): preservar formulário após conflito` |
| `docs` | `docs(arquitetura): definir contrato de contatos` |
| `test` | `test(contatos): verificar isolamento entre agendas` |
| `refactor` | `refactor(frontend): extrair formulário de contato` |
| `build` | `build(docker): empacotar API e frontend` |
| `ci` | `ci: executar testes no GitHub Actions` |

## Ajuda e preenchimento por frase

Na agenda autenticada, abra **Ajuda** e pergunte, por exemplo, “Meu link de cadastro expirou”. A busca textual usa os artigos Markdown em `docs/suporte` e funciona no Compose sem chaves. Com `GROQ_API_KEY` no servidor, o backend envia os trechos relevantes e os termos da consulta reconhecidos na base para obter uma resposta sintetizada com fontes. Configure o modelo por `GROQ_MODELO`. Quando a síntese está indisponível, a interface mostra os artigos encontrados.

Em **Novo contato → Preencher por frase**, experimente “Adicione Henrique com número (11) 98765-4321 e e-mail henrique@example.com”. A API .NET extrai os campos localmente. Revise o formulário e clique em **Salvar contato** para gravar. O cadastro usa as mesmas regras do formulário manual.

O roteiro `verificar-compose.mjs` cobre a ajuda sem chave e o preenchimento por frase. Os testes .NET usam respostas simuladas da Groq para verificar citações e o comportamento quando o serviço responde com HTTP 429.
