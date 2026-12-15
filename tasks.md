# Tarefas SDD · Agenda telefônica

**Estado** — plano aprovado e implementação publicada. O [pipeline de aceite](https://github.com/cDuarte05/Agenda---Teste-Suporte-N2/actions/runs/49430340573) validou a versão implementada.

| ID | Dependência | Tarefa | Verificação |
|---|---|---|---|
| T01 | Aprovação | Fixar título HTML e cabeçalho global. | Título e cabeçalho exibem “Agenda telefônica” no acesso, cadastro e agenda. |
| T02 | Aprovação | Definir campos de perfil e migração de `RegistroPendente`. | Aplicar migrations em banco vazio e cópia do esquema existente. Contatos e contas continuam acessíveis. |
| T03 | T02 | Implementar geração, armazenamento por hash, expiração e reenvio de token. | Testes com relógio fixo cobrem token ativo, vencido, inválido e substituído. |
| T04 | T03 | Implementar adaptador SMTP e solicitação com resposta uniforme e limite de frequência. | Testar 202, 429, transporte indisponível e ausência de dados sensíveis em logs. |
| T05 | T03 | Implementar verificação e autorização de conclusão. | POST aceita o token uma vez, retorna e-mail e configura o cookie. Reuso e token vencido falham. |
| T06 | Aprovação | Escolher biblioteca e unificar contratos de telefone no frontend e backend. | Casos comuns em BR, PT e países com +1 são interpretados igualmente; números inválidos falham no backend. |
| T07 | T05, T06 | Concluir cadastro no Identity em transação. | Senha e telefone inválidos são rejeitados. Duas conclusões concorrentes criam uma única conta confirmada. Login funciona depois da conclusão. |
| T08 | T06 | Implementar seletor, catálogo, busca, lista e acessibilidade. | Buscar `55`, `+55`, `351` e nome sem acento. `1` oferece escolhas. Lista é rolável, e Escape e fechar devolvem o foco. |
| T09 | T06, T08 | Implementar máscara progressiva e entrada telefônica. | BR aplica as máscaras de 10 e 11 dígitos, outros países respeitam metadados. Testar letras, colagem, cursor, exclusão de dígito e `inputMode`. |
| T10 | T06, T09 | Migrar telefones de contatos e substituir o campo no cadastro e edição. | Contatos anteriores mantêm o número correto na API, na discagem e na edição. Pesquisa e duplicidade continuam funcionando. |
| T11 | T04, T05, T07, T09 | Implementar telas de solicitação, validação e conclusão. | Link e entrada manual liberam formulário com e-mail bloqueado. Reenvio, erros e expiração orientam a recuperação. |
| T12 | T01, T08, T10, T11 | Revisar composição mobile-first e teclado. | A 360, 375 e 430 px, sem rolagem horizontal e com alvos de 44 px. Verificar teclado, zoom e popover em desktop. |
| T13 | T04 | Adicionar SMTP local ao Compose e documentar as portas, variáveis e configuração. | Um comando sobe a agenda e a caixa de teste. A mensagem recebida contém URL para o ambiente local. |
| T14 | T07, T10, T11, T12, T13 | Validar fluxo completo e preparar evidência. | Em clone limpo, solicitar e-mail, abrir mensagem, concluir cadastro, entrar e criar contato com DDI. Executar regressão de backend/frontend, conferir volume, atualizar README e marcar os critérios verificados. |

## Evidências

- 19 testes de backend aprovados, incluindo migração de contato existente, validade e reenvio do token, conclusão concorrente e validação de país.
- 4 testes de frontend aprovados, incluindo preservação de formulário e conclusão com resposta HTTP 201 sem corpo.
- Navegador no Compose verificou e-mail entregue ao Mailpit, link, código manual, login, cadastro e edição de contato, DDI compartilhado e máscaras brasileiras. Também verificou ausência de rolagem horizontal a 360, 375 e 430 px, alvos de 44 px e fechamento do seletor pelo teclado.
