# Tarefas SDD · Agenda telefônica

## Fase Atual — Refatoração Front-end (Vue) & UI/UX

| ID | Depende de | Tarefa | Estado | Verificação |
|---|---|---|---|---|
| T24 | — | Sincronizar retroativamente `spec.md`, `plan.md` e `tasks.md` com os commits até `9a14d2f` e planejar a refatoração front-end. | Concluída | Artefatos SDD alinhados ao histórico e à regra de preservação do backend. |
| T25 | T24 | Remover PrimeVue e estruturar Design System CSS (`tokens.css`, `base.css`, `wallpapers.css`) Mobile-First com tema escuro coerente em todos os controles e camada de contraste nos papéis de parede. | Pendente | `npm run build` limpo; `color-scheme: dark`, `<select>`, `<option>`, modais e scrollbars seguem o tema. |
| T26 | T25 | Criar serviço HTTP (`services/api.ts`), composables (`useDebounce`, `useTema`), componentes UI nativos (`ui/`), layout (`layout/`) e telas de Acesso/Cadastro. | Pendente | Navegação mobile/desktop responsiva (`>= 44px`), bundle reduzido sem bibliotecas pesadas. |
| T27 | T26 | Refatorar `utils/telefone.ts`, `SeletorDdi.vue`, `CampoTelefone.vue`, `utils/imagens.ts` e `SeletorDeImagem.vue` (DDI por digitação/rolagem, máscara `+55 (19) 99999-9999`, compressão `<canvas>`). | Pendente | Avatares `<= 256px / 50 KB` e papéis `<= 1280px / 150 KB`; zero letras no campo telefone. |
| T28 | T27 | Refatorar gestão de Contatos (`useContatos`, busca com debounce, `ListaDeContatos`, `FormularioDeContato`, `EntradaDeContatoPorFrase`) e `MeuPerfil.vue` com lazy loading. | Pendente | `Agenda.vue` integrada com `defineAsyncComponent` nos fluxos secundários. |
| T29 | T28 | Adicionar endpoint pontual `RecuperacaoDeSenhaController.cs` (sem alterar arquivos existentes do backend) e implementar fluxo `RecuperarSenha.vue` + Widget de Chat Flutuante (`components/ajuda/`). | Pendente | Chat estilo bolha IFConnect sem mensagens bloqueantes antigas; recuperação de senha funcional; 35 testes backend intactos. |
| T30 | T29 | Criar suíte completa de testes front-end em Vitest (`telefone`, `SeletorDdi`, `Contatos`, `ChatAjuda`, `TemaERecuperacao`). | Pendente | `npm test` e `npm run build` com 100% de aprovação. |
| T31 | T30 | Redigir `docs/ARCHITECTURE.md`, `docs/UX-DESIGN.md` e atualizar `README.md`, `spec.md`, `plan.md` e `tasks.md` com métricas finais. | Pendente | Documentação completa, builds/testes revalidados e commits locais semânticos sem push. |

---

## Histórico Sincronizado (`e26f35e` → `9a14d2f`)

- [x] **T01–T14 (Fases 1 e 2 — Base, Cadastro por E-mail, Seletor DDI e Máscara):** Título "Agenda telefônica", tokens com hash e expiração de 30 min, `CampoTelefone.vue`, `SeletorDdi.vue`, layout `360px`/`375px`/`430px` sem scroll horizontal, 19 testes backend e 4 frontend (`5bd70cb`–`e6e8a7d`).
- [x] **T15–T23 (Fase 3 — Meu Perfil, Mídias, MailKit e Brevo/Resend):** Adaptadores MailKit SMTP, Resend e Brevo HTTPS; aba Meu Perfil; compressão Canvas; papéis de parede; isolamento por usuário; máscara na listagem (`cc3bd80`–`98441ca`).
- [x] **T-INFRA & T-IA (Fase 4 — PostgreSQL/Supabase, Ajuda N2 e Cadastro por Frase):** Suporte PostgreSQL/Supabase (`6bcb61c`–`5626675`), `AjudaController` com KB Markdown + Groq opcional (`fc4e042`–`44db59d`) e `Location` pública HTTPS (`b99f016`–`9a14d2f`), totalizando 35 testes backend aprovados.
