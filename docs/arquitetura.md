# Arquitetura

## ADR 001 · Aplicação de processo único

**Decisão** — ASP.NET Core em .NET 10 com controllers, Vue 3 com TypeScript e PrimeVue. O ASP.NET Core entrega o build estático e a API no mesmo endereço. Em desenvolvimento, o Vite encaminha `/api` para a API. Um Dockerfile com múltiplos estágios entrega apenas o runtime e os arquivos publicados. O Compose expõe o serviço na interface local.

**Motivo** — o avaliador consegue iniciar a agenda com um comando. Há um único endereço para interface e API e uma única aplicação para diagnosticar.

## ADR 002 · CQRS no código e EF Core com SQLite

**Decisão** — separar casos de uso de escrita e leitura em um projeto de API. Um repositório específico para contatos concentra a persistência de escrita. As consultas recebem o usuário atual, projetam para DTOs com EF Core e aplicam ordenação e paginação. O banco é compartilhado. FluentValidation valida entradas e o índice único composto por proprietário e e-mail normalizado protege a consistência, inclusive com concorrência.

SQLite roda em um volume nomeado e recebe migrations versionadas na inicialização. Os testes de integração também usam SQLite temporário. A troca de provedor será avaliada se a aplicação precisar de concorrência de escrita sustentada ou múltiplas réplicas.

```mermaid
flowchart LR
    Tela["Vue e PrimeVue"] --> Controlador["ContatosController"]
    Controlador --> Comando["Comandos de contatos"]
    Controlador --> Consulta["Consultas de contatos"]
    Comando --> Validacao["FluentValidation"]
    Validacao --> Repositorio["IRepositorioDeContatos"]
    Repositorio --> EF["EF Core"]
    Consulta --> EF
    EF --> Banco[("SQLite em volume")]
```

### Fronteiras no código

| Fronteira | Responsabilidade |
|---|---|
| `ContatosController` | Protocolo HTTP, usuário autenticado e status. |
| `ComandosDeContatos` | Coordenar criação, edição, exclusão e validações. |
| `ConsultasDeContatos` | Buscar um contato ou projetar a lista paginada. |
| `Contato` | Dados do contato e normalização do domínio. |
| `IRepositorioDeContatos` | Acesso de escrita com recorte por proprietário. Implementação registrada por DI. |
| `PaginaDeContatos.vue` | Coordenar busca, paginação e ações. |
| `TabelaDeContatos.vue`, `BuscaDeContatos.vue` | Exibir contatos e emitir ações da interface. |
| `FormularioDeContato.vue` | Reutilizar campos e validação de apresentação na criação e edição. |
| `ConfirmacaoDeExclusao.vue` | Apresentar o nome e confirmar a remoção. |

Criar abstrações onde houver uma fronteira real ou reuso. Compartilhar o formulário e o cliente HTTP. Introduzir serviços pequenos por finalidade e manter o mapeamento de DTOs simples explícito.

## ADR 003 · Autenticação e diagnóstico

**Decisão** — usar ASP.NET Core Identity e sessão por cookie HTTP-only no cliente servido pela API. Proteger operações autenticadas que alteram dados com antiforgery. O identificador do usuário vem da sessão, e a consulta ao banco filtra pelo proprietário. Usar log estruturado com operação, status, código de erro e `traceId`. Manter tokens, credenciais, corpos e valores pessoais fora dos logs.

Swagger UI deve ficar disponível no perfil local de demonstração com um fluxo documentado para operações autenticadas. Duas contas fictícias permitem testar isolamento. Expor verificações de saúde para processo e banco.

## Contrato inicial de contatos

| Operação | Rota | Sucesso |
|---|---|---|
| Listar ou buscar | `GET /api/contatos?busca=&pagina=1&tamanho=20` | 200 com itens, total e paginação |
| Consultar | `GET /api/contatos/{id}` | 200 |
| Cadastrar | `POST /api/contatos` | 201 com cabeçalho Location |
| Editar | `PUT /api/contatos/{id}` | 200 |
| Excluir | `DELETE /api/contatos/{id}` | 204 |

O corpo de escrita tem `nome`, `email` e `telefone`. Nome exige 2 a 120 caracteres após aparar espaços. E-mail exige formato válido, até 254 caracteres e unicidade por agenda após normalização. Aceitar telefone brasileiro com DDD, 8 ou 9 dígitos locais e prefixo +55 opcional. Armazenar com +55 e dígitos, permitindo telefones compartilhados.

Usar ProblemDetails com `codigo`, `traceId` e erros por campo quando houver. Entrada inválida retorna 400, falta de sessão retorna 401, contato ausente ou de outra agenda retorna 404, e conflito de e-mail retorna 409 com `EMAIL_JA_CADASTRADO`.

## ADR 004 · Extensões opcionais

**RabbitMQ** — perfil opcional para demonstrar histórico assíncrono. Se implementado, persistir evento na mesma transação da alteração, publicar com confirmação do broker e deduplicar no consumidor por id de evento. O aceite exige verificar recuperação após indisponibilidade.

**Cadastro por texto** — “Adicionar por texto” preenche uma prévia no mesmo formulário. O modelo extrai nome, telefone e e-mail. O backend aplica as validações e grava após confirmação pelo fluxo normal do CRUD. `111` deve aparecer como telefone inválido. O recurso exige configuração explícita do provedor, pois o texto pode conter dados pessoais.

**RAG de suporte** — recuperar artigos Markdown por código de erro e oferecer links locais. Se houver geração habilitada, sintetizar apenas os trechos recuperados com citações. Limitar a consulta ao código permitido e à documentação. Começar pela recuperação textual e avaliar embeddings com casos de busca reais.
