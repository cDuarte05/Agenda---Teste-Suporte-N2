# Plano SDD · Agenda telefônica

## Histórico da refatoração visual preservada na tag

A fase anterior realizou uma refatoração estrutural completa da camada de **Front-end (Vue 3 + TypeScript)** mantendo **100% de compatibilidade com os contratos de API e persistência existentes no backend (`9a14d2f`)**, adicionando apenas um controller pontual autocontido para suportar o fluxo de **"Esqueci a senha"**.

### 1. Princípio de Leveza e Remoção de Dependências Pesadas

- **PrimeVue 4 + `@primeuix/themes` (Aura customizado):** Integração via `definePreset(Aura, ...)` em `main.ts` com `darkModeSelector: '.tema-escuro'`, imports individuais por componente para tree-shaking e wrappers coesos (`BaseButton`, `BaseInput`, `BaseSelect`, `BaseModal`, `BaseAlert`) com controle absoluto dos tokens `--p-*` no tema escuro.
- **Carregamento sob demanda (`defineAsyncComponent`):** Módulos secundários (`FormularioDeContato`, `ModalExclusaoContato`, `MeuPerfil`, `RecuperarSenha`, painel interno do `ChatAjudaFlutuante`) carregam em chunks separados somente quando abertos.
- **Busca com debounce (`250ms`) e paginação:** Filtro instantâneo em `BarraDeBuscaContatos.vue` sem re-renderizações desnecessárias ou rajadas de requisições.
- **Compressão obrigatória via `<canvas>`:**
  - Avatares (perfil e contatos): redimensionamento para até `256x256px` em WebP (fallback JPEG) com limite de `50 KB`.
  - Papéis de parede personalizados: redimensionamento para até `1280px` no maior lado com limite de `150 KB`.

### 2. Arquitetura de Componentes Vue e Composables (`src/agenda-web/src/`)

```text
src/
│   ├── main.ts             # Configura PrimeVue 4 + Aura customizado (.tema-escuro) e estilos base
├── Agenda.vue
├── styles/
│   ├── tokens.css          # Tokens semânticos claro/escuro + color-scheme
│   ├── base.css            # Mobile-first (360px->desktop), alvos >=44px, selects/scrollbars escuros
│   └── wallpapers.css      # Fundos (padrao, aurora, areia, trama, personalizado) + camada de contraste
├── services/
│   └── api.ts              # Cliente HTTP cookie + X-CSRF-TOKEN preservando payloads da API
├── utils/
│   ├── telefone.ts         # Catálogo DDI, máscaras BR/internacional e exibição (+55 (19) 99999-9999)
│   └── imagens.ts          # Compressão obrigatória em <canvas> (256px/50KB e 1280px/150KB)
├── composables/
│   ├── useDebounce.ts      # Debounce reativo para busca
│   ├── useTema.ts          # Estado de tema/papel de parede, color-scheme e limpeza no logout
│   └── useContatos.ts      # Estado paginado de contatos, busca e CRUD
└── components/
    ├── ui/                 # Wrappers PrimeVue (BaseButton, BaseInput, BaseSelect, BaseModal, BaseAlert) + AvatarBadge
    ├── layout/             # CabecalhoDaAplicacao, NavegacaoPrincipal
    ├── auth/               # AcessoDaAgenda, CadastroDaAgenda, RecuperarSenha
    ├── telefone/           # SeletorDdi (bottom sheet mobile / popover desktop), CampoTelefone
    ├── contatos/           # BarraDeBuscaContatos, ListaDeContatos, FormularioDeContato, EntradaDeContatoPorFrase, ModalExclusaoContato
    ├── perfil/             # MeuPerfil, SeletorDeImagem
    └── ajuda/              # ChatAjudaFlutuante, ChatAjudaCabecalho, ChatAjudaMensagens, ChatAjudaSugestoes, ChatAjudaEntrada
```

### 3. Contratos de API Preservados (Compatibilidade Integral com `9a14d2f`)

| Domínio | Rotas preservadas | Observação de integração |
|---|---|---|
| Sessão e CSRF | `GET /api/sessao/token`, `POST /api/sessao/entrar`, `POST /api/sessao/sair` | Cookie HttpOnly + `X-CSRF-TOKEN` automático em requisições mutáveis. |
| Cadastro | `POST /api/cadastro/solicitacoes`, `/verificacoes`, `/conclusoes` | Fluxo em 3 etapas com link `/?cadastro=verificar#token=...`. |
| Contatos | `GET/POST /api/contatos`, `GET/PUT/DELETE /api/contatos/{id}`, `POST /api/contatos/rascunhos` | Paginação, busca, DDI + telefone canônico e extração por frase. |
| Perfil e Aparência | `GET/PUT /api/perfil`, `PUT /api/perfil/senha`, `GET/PUT /api/perfil/preferencias` | Temas `claro`/`escuro` e papéis `padrao`, `aurora`, `areia`, `trama`, `personalizado`. |
| Mídias | `GET /api/midias/{id}`, `PUT/DELETE /api/perfil/avatar`, `/api/perfil/papel-de-parede`, `/api/contatos/{id}/avatar` | Upload multipart já comprimido via `<canvas>`. |
| Ajuda N2 | `POST /api/ajuda/consultas` | Higienização automática no widget para evitar bloqueios falsos de texto. |
| Recuperação de Senha (adição pontual) | `POST /api/recuperacao-senha/solicitacoes`, `/validacoes`, `/redefinicoes` | Controller novo autocontido via `IDataProtectionProvider` + `SecurityStamp` sem alterar arquivos existentes. |

---

## Histórico Sincronizado das Fases Anteriores (`e26f35e` → `9a14d2f`)

- **Fase 1 (Base da Agenda):** API .NET 10 com EF Core, CQRS em memória/SQLite, Vue 3, Docker Compose e CI (`e26f35e`–`fdf5382`).
- **Fase 2 (Verificação por E-mail & DDI):** `CadastroController`, `RegistroPendente`, `libphonenumber`, `CampoTelefone` e `SeletorDdi` responsivos (`a1499fd`–`e6e8a7d`).
- **Fase 3 (Meu Perfil, Mídias & SMTP MailKit):** Aba Meu Perfil, compressão Canvas, papéis de parede, troca de senha e adaptadores MailKit/Resend/Brevo (`cc3bd80`–`a47b7f6`).
- **Fase 4 (PostgreSQL/Supabase & Suporte N2):** Suporte opcional a PostgreSQL/Supabase, `AjudaController` com base Markdown `docs/suporte/kb-*.md`, síntese opcional Groq e `RascunhoDeContatoController` (`6bcb61c`–`9a14d2f`).

## Continuação após a refatoração

A tag ux-refatoracao-validada-local registra a base visual. O cadastro por frase começa na bolha autenticada e passa pelo endpoint de rascunho .NET. A agenda só grava após confirmação no formulário existente. A busca assistida usa o filtro da conta. A ajuda documental preserva as fontes e o modo sem chaves.

Em seguida, alinhar a recuperação a 15 minutos, validação de confirmação e consumo transacional. Separar leituras Dapper parametrizadas por usuário e escritas EF Core, mapear DTOs com AutoMapper e validar contratos com FluentValidation. Manter Identity para senhas e proteger a API com JWT, isolamento e Swagger Bearer. Usar outbox transacional e Worker RabbitMQ com deduplicação, retentativas e fila de falhas para os e-mails. Manter MailKit com Mailpit no Compose e Brevo por HTTPS na publicação. Validar SQLite/PostgreSQL e execução local em um comando antes de publicar na master.

### Registro da implementação

A recuperação preserva o contrato /api/recuperacao-senha com solicitacoes, validacoes e redefinicoes. O link recebido usa /reset-password?token=…, e a API valida confirmação e hash antes de consumir o token junto com a troca de senha. JWT usa cookie no Vue e header Bearer para a API. A renovação usa o token vigente e troca seu identificador em transação. Logout e troca de senha invalidam as credenciais antigas.

As consultas de contatos, perfil e mídias usam Dapper nos dois bancos. As escritas mantêm EF Core e seus índices. AutoMapper mapeia resultados do CRUD e FluentValidation valida os contratos. O Swagger registra Bearer para operações protegidas. A outbox e o Worker RabbitMQ estão no Compose com Mailpit. A produção pode usar Brevo direto até receber infraestrutura própria para a fila.

### RAG de suporte

Manter o percurso Markdown → recuperação textual ou híbrida → síntese opcional → fontes verificadas. O índice Gemini se limita à base pública e é versionado por seu conteúdo. A busca por código e a busca textual funcionam sem chaves. A avaliação de recuperação usa Recall@3 com um repertório de perguntas fictícias. Consulte docs/suporte/rag.md para o roteiro operacional e a avaliação externa optativa.

## Demonstração para avaliação

O atalho do Windows usa o Compose existente. A preparação em modo de demonstração cria uma conta fictícia local e popula sua agenda apenas na primeira criação. O cadastro via e-mail usa os mesmos exemplos durante a transação de conclusão, vinculando-os ao novo usuário.
