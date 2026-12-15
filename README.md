# Agenda telefônica

[Abrir a agenda publicada](https://agenda-teste-suporte-n2-production.up.railway.app/) · [Especificação SDD](spec.md) · [Arquitetura no código](docs/arquitetura.md) · [Matriz de aceite](docs/aceite.md)

Desafio técnico de Suporte N2 com ASP.NET Core (.NET 10), Vue 3, PrimeVue e Swagger. A agenda oferece CRUD de nome, e-mail e telefone com DDI. Cada conta tem seus próprios contatos, perfil e preferências.

## Avaliar em poucos minutos

**Online.** Crie uma conta com seu e-mail, confirme o link recebido e entre. Sua agenda já começa com cinco contatos fictícios, como Diretoria de TI, Service Desk e Plantão de Aplicações N3. Use-os para buscar, editar ou excluir contatos. Os números servem para testar DDI, máscara e a ação de abrir o discador. Abra **Ajuda** e pergunte “O que é esse prefixo?”. A resposta deve citar o **KB-004**.

**Windows.** Com o Docker Desktop aberto, dê dois cliques em [Iniciar-Agenda.bat](Iniciar-Agenda.bat). Ele sobe o Compose, aguarda a API e abre a agenda no navegador. Em qualquer sistema com Docker Compose, também é possível executar na raiz:

```cmd
docker compose up --build
```

Abra a [agenda local](http://localhost:8080) e entre como **Henrique Suporte N2**, com `henrique.n2@example.com` e a senha fictícia `AgendaDemo!2026`. A conta já está confirmada e vem com os cinco contatos de exemplo. O Compose sobe SQLite, RabbitMQ, Worker e [Mailpit](http://localhost:8025) sem exigir chaves. Para uma agenda vazia ou para testar o isolamento, use `analista@example.com` ou `revisor@example.com`, com a senha fictícia `Agenda-N2!2026`. Para usar PostgreSQL localmente, execute `docker compose -f docker-compose.yml -f compose.postgres.yaml up --build`.

1. No chat, escreva `Adicione Henrique com número (11) 98765-4321 e e-mail henrique@example.com`. Revise os campos e clique em **Salvar contato**.
2. Escreva `Busque Henrique`. Confira o filtro, edite o contato e teste a confirmação de exclusão.
3. Consulte `EMAIL_JA_CADASTRADO` na Ajuda, abra o **KB-001** e siga o roteiro de triagem do conflito. [Procedimento N2](docs/suporte/kb-001-email-duplicado.md)
4. No Compose, saia e abra **Esqueci minha senha**. Solicite o link, abra-o no Mailpit, defina e confirme a nova senha. O link vence em 15 minutos e tem uso único.

## Capturas da agenda

Lista com contatos fictícios na demonstração local.

![Agenda telefônica com quatro contatos fictícios, busca e ações de edição e exclusão](docs/capturas/agenda-lista.png)

[Seletor de DDI no celular](docs/capturas/agenda-mobile-ddi.png) · [Chat com trecho da base de suporte](docs/capturas/agenda-chat-fontes.png)

## Padrões arquiteturais

A aplicação é um monólito modular. O ASP.NET Core serve a API e o Vue na mesma origem. O backend organiza os módulos por responsabilidade, como Contatos, Autenticação, Perfis e Ajuda. [Diagrama e mapa do código](docs/arquitetura.md)

- **Controllers, serviços, repositórios e interfaces.** `ContatosController` define o contrato HTTP. `ComandosDeContatos` coordena as operações de escrita por meio de `IRepositorioDeContatos`. `ServicoDeCadastro` coordena o registro. `Program.cs` reúne as dependências no contêiner nativo do .NET. [Controller](src/Agenda.Api/Contatos/ContatosController.cs) · [Comandos e repositório](src/Agenda.Api/Contatos/ComandosDeContatos.cs) · [Serviço](src/Agenda.Api/Autenticacao/ServicoDeCadastro.cs) · [DI](src/Agenda.Api/Program.cs)
- **CQRS e persistência.** Criação, edição e exclusão usam EF Core. As consultas usam SQL parametrizado via Dapper, com filtro por usuário, e AutoMapper projeta os resultados. Os dois caminhos compartilham o mesmo banco. SQLite é o padrão local e PostgreSQL atende a publicação no Supabase. [Consultas e mapeamento](src/Agenda.Api/Contatos/ConsultasDeContatos.cs) · [Contexto do EF Core](src/Agenda.Api/Infraestrutura/BancoDaAgenda.cs)
- **Segurança.** O ASP.NET Core Identity protege as senhas. A interface usa JWT em cookie HttpOnly e antiforgery nas mutações. O Swagger aceita Bearer. Cada consulta e comando privado respeita o proprietário dos dados. [JWT e revogação](src/Agenda.Api/Autenticacao/SessaoJwt.cs) · [Testes HTTP de isolamento](testes/Agenda.Testes/FluxoDeContatos.cs)
- **Outbox transacional e Worker.** No Compose, o evento do e-mail é gravado junto com o token. O RabbitMQ transporta o ID, e o Worker envia a mensagem com retentativas e encaminhamento de falhas definitivas. A agenda publicada envia pelo Brevo via HTTPS. [Outbox](src/Agenda.Api/Autenticacao/EntregaTransacional.cs) · [Worker](src/Agenda.Api/Autenticacao/WorkerDeEmail.cs) · [Operação](docs/publicacao.md)
- **Componentização Vue.** Busca, listagem, formulário, confirmação de exclusão, DDI, perfil e Ajuda têm componentes próprios, com controles de UI compartilhados. [Componentes](src/agenda-web/src/components)
- **RAG de suporte N2.** A Ajuda prioriza códigos de erro, combina busca textual e vetorial quando o Gemini está habilitado e cita os artigos usados. A Groq pode sintetizar a orientação. [Arquitetura e operação do RAG](docs/suporte/rag.md)

## Requisitos do desafio

| Requisito | Onde verificar |
| --- | --- |
| CRUD de nome, e-mail e telefone em .NET 6 ou superior e Vue | ASP.NET Core em .NET 10 e Vue 3 com PrimeVue. A tela cria, lista, edita e exclui contatos. [API](src/Agenda.Api/Agenda.Api.csproj) · [Interface](src/agenda-web/src/components/contatos) |
| Regras de negócio e validações | Nome entre 2 e 120 caracteres, e-mail válido e único por agenda, telefone validado pelo país. A duplicidade também é protegida por índice único, com resposta `409`. [Validador](src/Agenda.Api/Contatos/ValidadorDeContato.cs) · [Testes das regras](testes/Agenda.Testes/RegrasDeContato.cs) |
| Padrões de projeto e organização do código | Controller HTTP, serviços, repositório com interface e DI nativa, organizados por módulo. [Mapa de responsabilidades](docs/arquitetura.md#padrões-no-código) |
| EF Core e bibliotecas auxiliares | EF Core com migrations para [SQLite](src/Agenda.Api/Infraestrutura/Migracoes) e [PostgreSQL](src/Agenda.Api/Infraestrutura/MigracoesPostgres). Dapper lê e AutoMapper projeta contatos. FluentValidation valida as entradas. [Consultas](src/Agenda.Api/Contatos/ConsultasDeContatos.cs) · [Validações](src/Agenda.Api/Infraestrutura/ValidarContratos.cs) |
| Swagger | OpenAPI no ambiente local, com suporte a JWT Bearer. [Configuração](src/Agenda.Api/Program.cs) · [Swagger local](http://localhost:8080/swagger) |
| Cobertura de backend | xUnit com testes de regras, comandos e integração HTTP. Nesta revisão, **45 aprovações**, **61,90% de linhas** e **53,51% de ramos** no relatório Coverlet. A avaliação com Gemini real roda separadamente. [Suíte](testes/Agenda.Testes) |
| Componentização no frontend | Formulário, tabela, busca e confirmação de exclusão separados, com seletor de DDI e controles reutilizáveis. [Contatos](src/agenda-web/src/components/contatos) · [Telefone](src/agenda-web/src/components/telefone) |

| Diferencial | Onde verificar |
| --- | --- |
| CQRS | [Comandos EF Core](src/Agenda.Api/Contatos/ComandosDeContatos.cs) · [Consultas Dapper](src/Agenda.Api/Contatos/ConsultasDeContatos.cs) |
| Autenticação e segurança | JWT revogável, antiforgery, isolamento por usuário e recuperação de senha. [Testes de contatos](testes/Agenda.Testes/FluxoDeContatos.cs) · [Testes de cadastro e sessão](testes/Agenda.Testes/FluxoDeCadastro.cs) |
| RabbitMQ | Broker, outbox e Worker com envio local para o Mailpit. [Docker Compose](docker-compose.yml) · [Evidência de recuperação da fila](tasks.md#continuação-da-revisão-sdd) |
| Testes de frontend | **22 testes** com Vitest, incluindo contatos, DDI e chat. O GitHub Actions também executa o roteiro de navegador em Compose, com SQLite e PostgreSQL. [Suíte Vue](src/agenda-web/src/__tests__) · [Execução de referência](https://github.com/cDuarte05/Agenda---Teste-Suporte-N2/actions/runs/49602441887) |
| Dockerfile | Build multi-stage de Vue e .NET, com execução como usuário sem privilégios. [Dockerfile](Dockerfile) |

### Manter a demonstração online após o Trial

1. No painel do workspace, selecione **Free** em [Plans](https://railway.com/workspace/plans) quando a opção estiver disponível. Se o Trial já tiver terminado, publique novamente o serviço da `master`. O plano Free custa US$ 0, dispensa cartão e inclui US$ 5 de recursos por mês. [Regras do plano gratuito](https://docs.railway.com/pricing/free-plan)
2. Mantenha a API .NET e o Vue no mesmo serviço Railway, com PostgreSQL no Supabase e Brevo via HTTPS. RabbitMQ e Worker fazem parte da execução local com Docker Compose. O serviço do plano Free pode dormir entre acessos e a primeira resposta pode demorar. Se a franquia acabar, o Railway pausa o serviço até o próximo ciclo. Acompanhe a projeção em [Usage](https://railway.com/workspace/usage). [Limites do Railway](https://docs.railway.com/pricing/free-plan)
3. Depois da transição, verifique `/health/ready`, teste o login e solicite um e-mail de teste. Se o banco estiver pausado por baixa atividade, reative o projeto no painel do Supabase e repita a verificação. [Guia de publicação da agenda](docs/publicacao.md) · [Pausa e restauração do Supabase](https://supabase.com/docs/guides/platform/free-project-pausing)

## Testar

- **Swagger local.** Abra [Swagger](http://localhost:8080/swagger), obtenha o token em `POST /api/sessao/bearer` com a conta fictícia e use **Authorize**.
- **Backend.** Execute `dotnet test --collect "XPlat Code Coverage"` na raiz. O relatório fica em `testes/Agenda.Testes/TestResults`.
- **Frontend.** Em `src/agenda-web`, execute `npm ci`, `npm test` e `npm run build`.
- **Navegador no Compose.** Em `src/agenda-web`, execute `npx playwright-core install chromium` e `node verificar-compose.mjs` com a aplicação local em execução. O [workflow do GitHub Actions](.github/workflows/verificacao.yml) repete o fluxo em SQLite e PostgreSQL e verifica a persistência após reiniciar.

### PowerShell e capturas de tela

Com o Compose em execução, abra outro terminal na raiz e rode o teste da Ajuda no PowerShell 7. A saída mostra o modo de recuperação, a resposta e as fontes esperadas. O roteiro funciona com a conta fictícia e sem chaves de IA. [Roteiro PowerShell](scripts/testar-rag.ps1) · [Cenários do teste](docs/suporte/rag.md#teste-pelo-terminal-no-windows)

```powershell
pwsh -NoProfile -File scripts/testar-rag.ps1
```

A imagem abaixo apresenta a saída real do roteiro no PowerShell com o Compose em execução, sem chaves de IA. O teste encontrou os artigos KB-001, KB-004 e KB-007 e retornou `sem-fontes` para uma pergunta fora do escopo.

![Saída do PowerShell com três consultas que encontram artigos e uma pergunta fora do escopo](docs/capturas/powershell-rag.png)

[Índice das capturas](docs/capturas/)

### Cadastro e recuperação na agenda publicada

Validação em 15/12/2026 com uma conta de teste e entrega pelo Brevo em uma caixa Gmail.

| Fluxo | Resultado observado |
| --- | --- |
| Cadastro | Solicitação aceita (`202`), link HTTPS recebido, token validado (`200`) e conta criada (`201`). |
| Recuperação | Solicitação aceita (`202`), link HTTPS recebido, token validado (`200`) e senha redefinida (`204`). A API recusou a reutilização do token (`400`) e o login com a senha anterior (`401`). O login com a nova senha retornou `204`. |

Para repetir, cadastre uma conta de teste pelo e-mail. Na tela de login, use **Esqueci minha senha**, abra o novo link e entre com a senha redefinida. [Critérios e evidências de aceite](spec.md#81-aceite-dos-e-mails-na-publicação)

Para desenvolver sem Compose, execute `dotnet run --project src/Agenda.Api --no-launch-profile -- --Demonstracao=true --urls=http://localhost:8080` na raiz e `npm run dev` em `src/agenda-web`. Abra `http://localhost:5173`. Essa opção permite usar as contas fictícias. O fluxo de e-mail requer o transporte configurado ou o Compose.

## Documentação

- [Especificação](spec.md), [plano](plan.md) e [tarefas](tasks.md)
- [Arquitetura da aplicação](docs/arquitetura.md) e [decisões de UX](docs/UX-DESIGN.md)
- [Matriz de aceite e evidências](docs/aceite.md)
