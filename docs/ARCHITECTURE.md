# Arquitetura · Agenda telefônica

## Visão Geral

A **Agenda telefônica** combina um backend ASP.NET Core (.NET 10) com persistência EF Core (SQLite ou PostgreSQL) e uma camada Front-end refatorada em **Vue 3 + TypeScript + PrimeVue 4 (`@primeuix/themes` Aura)**, projetada com imports granulares (tree-shaking), lazy loading e CSS modular para abrir instantaneamente em dispositivos móveis e desktops.

```mermaid
flowchart LR
    SPA["Vue 3 + TypeScript (SPA leve)"] -->|Cookie HttpOnly + X-CSRF-TOKEN| API["ASP.NET Core (.NET 10)"]
    API --> AUTH["Sessao / Cadastro / RecuperacaoDeSenha"]
    API --> CONT["Contatos & Rascunho por Frase"]
    API --> PERF["Perfil, Preferências & Mídias"]
    API --> AJUDA["Ajuda N2 (KB Markdown + Groq opcional)"]
    AUTH --> ID["ASP.NET Core Identity"]
    CONT --> DB[("EF Core (SQLite / PostgreSQL)")]
    PERF --> DB
    AUTH --> MAIL["IEnviadorDeEmail (MailKit SMTP / Brevo / Resend)"]
```

---

## Front-end (Vue 3 + TypeScript)

### Organização de Pastas (`src/agenda-web/src/`)

| Diretório / Arquivo | Responsabilidade |
|---|---|
| `main.ts` | Configura o **PrimeVue 4** com `definePreset(Aura, ...)` (`darkModeSelector: '.tema-escuro'`), importa o Design System CSS e monta `Agenda.vue`. |
| `Agenda.vue` | Orquestrador principal de estado de sessão (`iniciando`, `acesso`, `cadastro`, `recuperar`, `agenda`), navegação por abas e carregamento sob demanda (`defineAsyncComponent`). |
| `styles/tokens.css` | Tokens semânticos para tema claro (`color-scheme: light`) e escuro (`color-scheme: dark`). |
| `styles/base.css` | Layout Mobile-First (`360px` → `641px` → `900px`), alvos de toque `>= 44px`, estilização consistente de controles nativos e scrollbars. |
| `styles/wallpapers.css` | Papéis de parede em CSS puro (`padrao`, `aurora`, `areia`, `trama`, `personalizado`) com camada de contraste translúcida. |
| `services/api.ts` | Cliente HTTP `solicitar<T>` com obtenção automática de `X-CSRF-TOKEN` em requisições mutáveis e tratamento tipado (`ErroDaApi`). |
| `composables/useDebounce.ts` | Debounce reativo de `250ms` com limpeza automática via `onScopeDispose`. |
| `composables/useTema.ts` | Controle de `Preferencias`, sincronização da classe `.tema-escuro` e `colorScheme` em `document.documentElement`, alternância rápida e limpeza ao sair. |
| `composables/useContatos.ts` | Paginação, busca com debounce, criação, edição, exclusão e envio de avatar de contatos. |
| `utils/telefone.ts` | Catálogo PT-BR de países (`libphonenumber-js/max`), sanitização de dígitos, máscara progressiva BR/internacional e formatador `exibirTelefone`. |
| `utils/imagens.ts` | Compressão obrigatória no cliente via HTML5 `<canvas>` (avatares `<= 256×256px` / `<= 50 KB`; papéis de parede `<= 1280px` / `<= 150 KB`). |

### Árvore de Componentes (`src/agenda-web/src/components/`)

- `ui/`: Wrappers desacoplados sobre PrimeVue 4 (`BaseButton.vue`, `BaseInput.vue`, `BaseSelect.vue`, `BaseModal.vue`, `BaseAlert.vue`) e `AvatarBadge.vue`.
- `layout/`: `CabecalhoDaAplicacao.vue`, `NavegacaoPrincipal.vue`.
- `auth/`: `AcessoDaAgenda.vue`, `CadastroDaAgenda.vue`, `RecuperarSenha.vue` (lazy).
- `telefone/`: `SeletorDdi.vue`, `CampoTelefone.vue`.
- `contatos/`: `BarraDeBuscaContatos.vue`, `ListaDeContatos.vue`, `EntradaDeContatoPorFrase.vue`, `FormularioDeContato.vue` (lazy), `ModalExclusaoContato.vue` (lazy).
- `perfil/`: `MeuPerfil.vue` (lazy), `SeletorDeImagem.vue`.
- `ajuda/`: `ChatAjudaFlutuante.vue`, `ChatAjudaPainel.vue` (lazy), `ChatAjudaCabecalho.vue`, `ChatAjudaMensagens.vue`, `ChatAjudaSugestoes.vue`, `ChatAjudaEntrada.vue`.

---

## Integração com o Backend Existente

Os principais contratos públicos são estes. Veja também a [arquitetura e seus pontos de entrada no código](arquitetura.md).

| Grupo | Rotas | Contrato e Segurança |
|---|---|---|
| Sessão | `GET /api/sessao/token`, `POST /api/sessao/entrar`, `POST /api/sessao/sair` | JWT em cookie HttpOnly com antiforgery para mutações. Bearer disponível para clientes da API. |
| Cadastro | `POST /api/cadastro/solicitacoes`, `/verificacoes`, `/conclusoes` | Token SHA-256 em `RegistroPendente` (30 min), cookie temporário de conclusão e entrega via MailKit/Brevo/Resend. |
| Recuperação de Senha (adição pontual) | `POST /api/recuperacao-senha/solicitacoes`, `/validacoes`, `/redefinicoes` | `RecuperacaoDeSenhaController` com token de 15 minutos, hash persistido, confirmação FluentValidation e consumo transacional. |
| Contatos | `GET/POST /api/contatos`, `GET/PUT/DELETE /api/contatos/{id}`, `POST /api/contatos/rascunhos` | CQRS no código (`ComandosDeContatos` + `ConsultasDeContatos`), `FluentValidation`, isolamento por `ProprietarioId`. |
| Perfil e Mídias | `GET/PUT /api/perfil`, `PUT /api/perfil/senha`, `GET/PUT /api/perfil/preferencias`, `GET /api/midias/{id}`, `PUT/DELETE /api/perfil/avatar`, `/api/perfil/papel-de-parede`, `/api/contatos/{id}/avatar` | Validação de imagem binária via `SkiaSharp` e controle de propriedade por `UsuarioId`. |
| Suporte N2 | `POST /api/ajuda/consultas` | Busca textual ou híbrida com Gemini e síntese opcional via Groq, com fontes validadas. |
