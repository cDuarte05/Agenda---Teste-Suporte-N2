# Tarefas SDD · Agenda telefônica

## Histórico da refatoração visual da tag

| ID | Depende de | Tarefa | Estado | Verificação |
|---|---|---|---|---|
| T24 | — | Sincronizar retroativamente `spec.md`, `plan.md` e `tasks.md` com os commits até `9a14d2f` e planejar a refatoração front-end. | Concluída | Commit `df7c9c6` (`chore(sdd)`). |
| T25 | T24 | Configurar **PrimeVue 4 + `@primeuix/themes` (Aura)** com `definePreset` e `darkModeSelector: '.tema-escuro'` + Design System CSS (`tokens.css`, `base.css`, `wallpapers.css`) com tema escuro coerente em todos os controles. | Concluída | `color-scheme: dark`, tokens `--p-*`, `Select`, `Dialog`, `Popover`, `<select>`, `<option>` e scrollbars escuros validados. |
| T26 | T25 | Criar serviço HTTP (`services/api.ts`), composables (`useDebounce`, `useTema`), wrappers PrimeVue (`ui/`), layout (`layout/`) e telas de Acesso/Cadastro. | Concluída | Tree-shaking por componente + bundle leve em Vite. |
| T27 | T26 | Refatorar `utils/telefone.ts`, `SeletorDdi.vue`, `CampoTelefone.vue`, `utils/imagens.ts` e `SeletorDeImagem.vue` (DDI por digitação/rolagem, máscara `+55 (19) 99999-9999`, compressão `<canvas>`). | Concluída | Avatares `<= 256px / 50 KB` e papéis `<= 1280px / 150 KB`; commit `5bb909e`. |
| T28 | T27 | Refatorar gestão de Contatos (`useContatos`, busca com debounce, `ListaDeContatos`, `FormularioDeContato`, `EntradaDeContatoPorFrase`) e `MeuPerfil.vue` com lazy loading. | Concluída | Chunks async separados no Vite build; commit `5bb909e`. |
| T29 | T28 | Adicionar endpoint pontual `RecuperacaoDeSenhaController.cs` (sem alterar arquivos existentes do backend) e implementar fluxo `RecuperarSenha.vue` + Widget de Chat Flutuante (`components/ajuda/`). | Concluída | 35/35 testes backend intactos; chat estilo IFConnect sem bloqueios falsos; commit `5771d50`. |
| T30 | T29 | Criar suíte completa de testes front-end em Vitest com PrimeVue (`telefone`, `SeletorDdi`, `Contatos`, `ChatAjuda`, `TemaERecuperacao`). | Concluída | 20/20 testes Vitest aprovados e `npm run build` limpo (`279db14`). |
| T31 | T30 | Redigir `docs/ARCHITECTURE.md`, `docs/UX-DESIGN.md` e atualizar `README.md`, `spec.md`, `plan.md` e `tasks.md` com métricas finais. | Concluída | Documentação completa, builds/testes revalidados e commits locais semânticos sem push. |

---

## Histórico Sincronizado (`e26f35e` → `9a14d2f`)

- [x] **T01–T14 (Fases 1 e 2 — Base, Cadastro por E-mail, Seletor DDI e Máscara):** Título "Agenda telefônica", tokens com hash e expiração de 30 min, `CampoTelefone.vue`, `SeletorDdi.vue`, layout `360px`/`375px`/`430px` sem scroll horizontal, 19 testes backend e 4 frontend (`5bd70cb`–`e6e8a7d`).
- [x] **T15–T23 (Fase 3 — Meu Perfil, Mídias, MailKit e Brevo/Resend):** Adaptadores MailKit SMTP, Resend e Brevo HTTPS; aba Meu Perfil; compressão Canvas; papéis de parede; isolamento por usuário; máscara na listagem (`cc3bd80`–`98441ca`).
- [x] **T-INFRA & T-IA (Fase 4 — PostgreSQL/Supabase, Ajuda N2 e Cadastro por Frase):** Suporte PostgreSQL/Supabase (`6bcb61c`–`5626675`), `AjudaController` com KB Markdown + Groq opcional (`fc4e042`–`44db59d`) e `Location` pública HTTPS (`b99f016`–`9a14d2f`), totalizando 35 testes backend aprovados.

## Continuação da revisão SDD

- [x] T32 · Mover o cadastro por frase para o chat, preencher o formulário e salvar só após confirmação. Remover o campo de frase do CRUD.
- [x] T33 · Aceitar perguntas com telefone ou e-mail e encaminhar buscas do chat à lista da conta. A Groq recebe apenas termos reconhecidos na base e trechos de suporte.
- [x] T34 · Atualizar o roteiro Compose para a bolha e verificar as fontes, o preenchimento e a persistência.
- [x] T35 · Adequar reset ao link /reset-password?token=…, token de 32 bytes com 15 minutos, confirmação via FluentValidation e consumo atômico. Verificar resposta uniforme e revogação.
- [x] T36 · Aplicar CQRS com EF Core e Dapper nos dois bancos, AutoMapper e FluentValidation nos contratos.
- [x] T37 · Integrar JWT com Identity, proteção e isolamento por usuário. Documentar payloads, erros e Bearer no Swagger.
- [x] T38 · Enfileirar registro e recuperação via RabbitMQ com outbox, Worker, retentativas e fila de falhas. Manter MailKit/Mailpit local e Brevo HTTPS no Railway.
- [x] T39 · Orquestrar aplicação, Worker, banco e RabbitMQ no Compose, sem chaves na demonstração. Cobrir fluxos com xUnit, Moq/FluentAssertions, Vitest e teste integrado.

- [x] T40 · Verificar a outbox sem broker. A API aceitou com HTTP 202, o Mailpit permaneceu vazio e o Worker entregou uma mensagem após iniciar o RabbitMQ. O token recebido passou na verificação com HTTP 200.
- T41 · Evolução opcional fora da entrega atual. A fila e o Worker rodam no Compose. No Railway, o Brevo entrega os links via HTTPS. Se a fila for adotada na nuvem, provisionar broker privado, Worker e chaves persistentes e repetir o aceite da seção 8.1.

- [x] T42 · Completar o RAG com índice Gemini versionado, fusão de rankings e recuperação textual sem chaves.
- [x] T43 · Validar códigos exatos, corpus, privacidade, fallback, persistência do índice e adaptação HTTP com provedores simulados.
- [x] T44 · Medir Recall@3 com Gemini real. Busca textual 9/12, busca híbrida 12/12 no repertório de avaliação.
- [x] T45 · Validar Gemini e Groq na publicação. A API autenticada retornou recuperação híbrida e os artigos KB-004 e KB-007. Monitorar a cota pelo painel do provedor.

## Demonstração para avaliação

- [x] T46 · Adicionar o atalho Windows e documentar a conta local fictícia com cinco contatos.
- [x] T47 · Incluir exemplos no cadastro confirmado e cobrir sua criação e isolamento no teste de integração.
