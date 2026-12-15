# Arquitetura da agenda

A aplicação usa um monólito modular .NET. A API serve o Vue compilado na mesma origem. O Worker é executado separadamente a partir da mesma imagem no Compose. SQLite usa um volume local. PostgreSQL tem migrations próprias e atende a agenda publicada no Supabase.

```mermaid
flowchart LR
    Vue["Vue / PrimeVue"] --> API["ASP.NET Core"]
    API --> Comando["Comandos e repositório"]
    API --> Consulta["Consultas Dapper"]
    Comando --> EF["EF Core"]
    EF --> Banco[("SQLite / PostgreSQL")]
    Consulta --> Banco
    EF --> Outbox[("Outbox no banco")]
    Outbox --> Worker["Worker"]
    Worker --> Rabbit["RabbitMQ"]
    Rabbit --> Worker
    Worker --> Email["MailKit / Mailpit no Compose"]
    API --> RAG["Recuperação de artigos"]
    RAG --> Gemini["Gemini opcional"]
    RAG --> Groq["Groq opcional"]
```

## Guia de código

| Quero entender | Onde começar |
| --- | --- |
| Como a aplicação inicia | [Program.cs](../src/Agenda.Api/Program.cs) registra a injeção de dependência, a autenticação, o Swagger e o banco. |
| Como um contato é criado | Abra o [formulário Vue](../src/agenda-web/src/components/contatos/FormularioDeContato.vue) e o [composable](../src/agenda-web/src/composables/useContatos.ts). A API recebe a solicitação no [ContatosController](../src/Agenda.Api/Contatos/ContatosController.cs) e delega a escrita aos [comandos](../src/Agenda.Api/Contatos/ComandosDeContatos.cs). |
| Como a lista é carregada | A [listagem Vue](../src/agenda-web/src/components/contatos/ListaDeContatos.vue) exibe os dados das [consultas Dapper](../src/Agenda.Api/Contatos/ConsultasDeContatos.cs), que filtram pelo usuário autenticado. |
| Onde os dados ficam | O [contexto EF Core](../src/Agenda.Api/Infraestrutura/BancoDaAgenda.cs) define entidades e índices. Veja também as [migrations SQLite](../src/Agenda.Api/Infraestrutura/Migracoes) e [PostgreSQL](../src/Agenda.Api/Infraestrutura/MigracoesPostgres). |
| Como a Ajuda funciona | O [chat Vue](../src/agenda-web/src/components/ajuda/ChatAjudaFlutuante.vue) chama a API de Ajuda. O [recuperador](../src/Agenda.Api/Ajuda/RecuperadorDeSuporte.cs) seleciona artigos da base e a resposta indica as fontes. |
| Onde conferir o comportamento | Os [testes HTTP de contatos](../testes/Agenda.Testes/FluxoDeContatos.cs) exercitam o CRUD e o isolamento por usuário. Os [testes Vue](../src/agenda-web/src/__tests__) cobrem componentes. |

## Padrões no código

| Fronteira | Responsabilidade |
|---|---|
| [ContatosController](../src/Agenda.Api/Contatos/ContatosController.cs) | Contrato HTTP e identidade do proprietário. Criação retorna 201 e Location. |
| [ComandosDeContatos e IRepositorioDeContatos](../src/Agenda.Api/Contatos/ComandosDeContatos.cs) | Coordenam criação, edição e exclusão. O repositório escreve com EF Core, sempre com recorte por proprietário. |
| [Contato](../src/Agenda.Api/Contatos/Contato.cs) e [ValidadorDeContato](../src/Agenda.Api/Contatos/ValidadorDeContato.cs) | Normalização e validação. Um índice único por proprietário e e-mail reforça a regra sob concorrência. |
| [ConsultasDeContatos e MapeamentoDeContatos](../src/Agenda.Api/Contatos/ConsultasDeContatos.cs) | Consulta parametrizada com Dapper, ordenação, paginação e projeção AutoMapper. A condição de propriedade aparece no SQL. |
| [ConsultasDePerfil](../src/Agenda.Api/Perfis/ConsultasDePerfil.cs) | Leituras de perfil e mídia via Dapper com filtro por usuário. |
| [SessaoJwt](../src/Agenda.Api/Autenticacao/SessaoJwt.cs) e [ValidarAntiforgery](../src/Agenda.Api/Autenticacao/ValidarAntiforgery.cs) | JWT, sessão revogável, cookie HttpOnly no Vue, Bearer no Swagger e antiforgery nas mutações via cookie. |
| [Program.cs](../src/Agenda.Api/Program.cs) | Composição via DI nativa, opções, limites, Swagger e seleção do provedor de banco e e-mail. |
| [EntregaTransacional](../src/Agenda.Api/Autenticacao/EntregaTransacional.cs) e [WorkerDeEmail](../src/Agenda.Api/Autenticacao/WorkerDeEmail.cs) | Persistem a outbox no banco, publicam o ID do evento, processam entregas com retentativas e encaminham falhas definitivas. |
| [RecuperadorDeSuporte](../src/Agenda.Api/Ajuda/RecuperadorDeSuporte.cs) | Prioriza códigos exatos e combina busca textual com similaridade por vetores. Síntese e validação de fontes ficam no backend. |
| [Componentes Vue](../src/agenda-web/src/components) | Separam chat, contatos, telefone, autenticação, perfil e controles de interface. |

As consultas e comandos compartilham o banco. Essa separação evita duplicar persistência para o volume do desafio. As operações de identidade usam ASP.NET Core Identity e EF Core. A agenda normaliza o telefone internacional, salva seus dígitos e expõe o número canônico com `+` e o país quando aplicável.

A criação e a edição validam nome, e-mail e telefone. Requisição inválida retorna 400. Ausência de sessão retorna 401. Um recurso ausente ou de outra conta retorna 404. E-mail duplicado na mesma agenda retorna 409 com `EMAIL_JA_CADASTRADO`. A API expõe `traceId` nos erros para triagem.

No Compose, o RabbitMQ entrega eventos ao Worker para envio ao Mailpit. Na publicação, o serviço usa o adaptador Brevo por HTTPS em envio direto. A outbox e o broker foram validados localmente, inclusive com recuperação após indisponibilidade. [Operação e configuração](publicacao.md)

A frase de cadastro entra apenas pelo chat e passa pelo endpoint da própria agenda para preencher o formulário. A confirmação usa o mesmo CRUD. A consulta N2 usa artigos públicos e termos filtrados, com respostas fundamentadas nas fontes recuperadas. [Operação do RAG](suporte/rag.md)
