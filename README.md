# Agenda telefônica

Desafio técnico de Suporte N2. Agenda de contatos com nome, e-mail e telefone internacional, desenvolvida em ASP.NET Core (.NET 10), Vue 3 e PrimeVue.

[Agenda publicada](https://agenda-teste-suporte-n2-production.up.railway.app/) · [Execução local](#executar-localmente) · [Banco de dados](#banco-de-dados) · [Guia de código](docs/arquitetura.md#guia-de-código) · [Decisões de hospedagem](docs/publicacao.md#decisões-de-hospedagem) · [Matriz de aceite](docs/aceite.md)

## Testar online

Na agenda publicada, crie uma conta e confirme o link recebido por e-mail. Ao entrar, você encontrará cinco contatos fictícios para testar busca, edição e exclusão.

## Executar localmente

No Windows, abra o Docker Desktop e dê dois cliques em [Iniciar-Agenda.bat](Iniciar-Agenda.bat). O atalho aguarda a API e abre a agenda no navegador. Em qualquer sistema com Docker Compose, também é possível executar na raiz do repositório:

```cmd
docker compose up --build
```

Abra a [agenda local](http://localhost:8080) e entre com o e-mail **henrique.n2@example.com** e a senha **AgendaDemo!2026**. A conta já vem confirmada e contém os cinco contatos fictícios.

O fluxo local funciona sem criar um arquivo `.env` e sem chaves de API. Para personalizar a configuração, use o [.env.example](.env.example) como modelo.

## Roteiro de avaliação

1. **CRUD.** Crie um contato, busque pelo nome, edite o telefone e exclua o registro.
2. **Cadastro pelo chat.** Abra **Ajuda** e escreva **Adicione Henrique com número (11) 98765-4321 e e-mail henrique@example.com**. Confira os dados e clique em **Salvar contato**.
3. **Triagem N2.** Pergunte **O que é esse prefixo?** e confira se o chat cita o KB-004. Procure também por `EMAIL_JA_CADASTRADO` para abrir o procedimento de diagnóstico do conflito. [Procedimento KB-001](docs/suporte/kb-001-email-duplicado.md)
4. **Recuperação de senha local.** Saia da sessão, clique em **Esqueci minha senha** e abra o link no [Mailpit](http://localhost:8025). Para preservar a senha da conta principal de demonstração, use **analista@example.com**, cuja senha inicial é **Agenda-N2!2026**.

## Banco de dados

| Ambiente | Banco e persistência |
| --- | --- |
| Docker Compose padrão | SQLite em `/dados/agenda.db`, persistido no volume `agenda-dados`. Reiniciar a aplicação preserva os contatos. |
| Docker Compose com PostgreSQL | PostgreSQL em um contêiner local, sem depender do Supabase. |
| Agenda publicada | PostgreSQL no Supabase, no esquema `agenda`. O Railway hospeda a API e o Vue. |

Para testar com PostgreSQL local, execute este comando na raiz em vez do Compose padrão:

```cmd
docker compose -f docker-compose.yml -f compose.postgres.yaml up --build
```

O EF Core aplica as migrations na inicialização e grava as alterações. O Dapper consulta o mesmo banco com SQL parametrizado. Os contatos são isolados por usuário, e o índice por usuário e e-mail impede duplicidade dentro de cada agenda. [Contexto EF Core](src/Agenda.Api/Infraestrutura/BancoDaAgenda.cs) · [Migrations SQLite](src/Agenda.Api/Infraestrutura/Migracoes) · [Migrations PostgreSQL](src/Agenda.Api/Infraestrutura/MigracoesPostgres)

## Arquitetura e requisitos

Monólito modular com Controllers, serviços, repositórios, interfaces e injeção de dependência. O CRUD usa CQRS com EF Core e Dapper, AutoMapper para projeção e FluentValidation para entrada. A interface é componentizada em Vue e os endpoints privados usam autenticação JWT.

No Compose, RabbitMQ e Worker processam os e-mails transacionais e o Mailpit permite conferi-los. Na agenda publicada, o Brevo faz o envio por HTTPS. O assistente de suporte responde com fontes da base de conhecimento e pode usar busca vetorial e síntese por IA conforme a configuração.

[Guia de código e diagrama](docs/arquitetura.md#guia-de-código) · [Requisitos e evidências](docs/aceite.md) · [Guia de publicação](docs/publicacao.md) · [Arquitetura do RAG](docs/suporte/rag.md)

## Logs e diagnóstico N2

A API e o Worker registram eventos consultáveis no terminal do Compose. Na publicação, os logs da API ficam no Railway e os eventos de entrega de e-mail no Brevo. A agenda não inclui um painel próprio de logs.

Para testar, tente cadastrar dois contatos com o mesmo e-mail na mesma conta. A API retorna HTTP 409 com `EMAIL_JA_CADASTRADO` e um `traceId`. Use esse identificador para localizar o conflito nos logs da API. [Roteiro de triagem KB-001](docs/suporte/kb-001-email-duplicado.md)

```powershell
docker compose logs --since 10m agenda
docker compose logs --since 10m worker rabbitmq
```

## Testes automatizados e Swagger

- **Swagger local.** Abra [Swagger](http://localhost:8080/swagger), obtenha o token em `POST /api/sessao/bearer` com a conta fictícia e use **Authorize**.
- **Backend.** Execute `dotnet test --collect "XPlat Code Coverage"` na raiz. O relatório fica em `testes/Agenda.Testes/TestResults`.
- **Frontend.** Em `src/agenda-web`, execute `npm ci`, `npm test` e `npm run build`.
- **Navegador no Compose.** Em `src/agenda-web`, execute `npx playwright-core install chromium` e `node verificar-compose.mjs` com a aplicação local em execução. O [workflow do GitHub Actions](.github/workflows/verificacao.yml) repete o fluxo em SQLite e PostgreSQL e verifica a persistência após reiniciar.

Na revisão de referência, passaram **45 testes de backend** e **22 de frontend**. O backend atingiu **62,07% de cobertura de linhas** e **53,57% de ramos**. O teste com Gemini real é opcional. [Execução do GitHub Actions com SQLite e PostgreSQL](https://github.com/cDuarte05/Agenda---Teste-Suporte-N2/actions/runs/49620613095)

O roteiro de PowerShell testa as respostas da Ajuda e as fontes em um Compose já iniciado. [Comando e cenários](docs/suporte/rag.md#teste-pelo-terminal-no-windows) · [Captura da execução](docs/capturas/powershell-rag.png)

## Capturas da agenda

![Agenda telefônica com quatro contatos fictícios, busca e ações de edição e exclusão](docs/capturas/agenda-lista.png)

[Seletor de DDI no celular](docs/capturas/agenda-mobile-ddi.png) · [Chat com trecho da base de suporte](docs/capturas/agenda-chat-fontes.png)

## Documentação

- [Especificação](spec.md) · [Plano](plan.md) · [Tarefas](tasks.md)
- [Decisões de UX](docs/UX-DESIGN.md) · [Aceite de cadastro e recuperação na agenda publicada](spec.md#81-aceite-dos-e-mails-na-publicação)
