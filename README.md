# Agenda telefônica

[Abrir a agenda publicada](https://agenda-teste-suporte-n2-production.up.railway.app/) · [Especificação SDD](spec.md) · [Arquitetura no código](docs/arquitetura.md) · [Matriz de aceite](docs/aceite.md)

Desafio técnico de Suporte N2 com ASP.NET Core (.NET 10), Vue 3, PrimeVue e Swagger. A agenda oferece CRUD de nome, e-mail e telefone com DDI. Cada conta tem seus próprios contatos, perfil e preferências.

## Avaliar em poucos minutos

**Online.** Crie uma conta com seu e-mail, confirme o link recebido e entre. Abra **Ajuda** e pergunte “O que é esse prefixo?”. A resposta deve citar o **KB-004**. Abra a fonte para conferir que o seletor fornece o DDI e o campo recebe o número nacional com código de área.

**Local.** Na raiz, com Docker Compose ativo, execute:

```cmd
docker compose up --build
```

Abra a [agenda local](http://localhost:8080) e entre com `analista@example.com` e a senha fictícia `Agenda-N2!2026`. O Compose sobe a agenda com SQLite, RabbitMQ, Worker e [Mailpit](http://localhost:8025), sem configurar chaves. Use `revisor@example.com` com a mesma senha para testar o isolamento. Para testar com PostgreSQL, execute `docker compose -f docker-compose.yml -f compose.postgres.yaml up --build`.

1. No chat, escreva `Adicione Henrique com número (11) 98765-4321 e e-mail henrique@example.com`. Revise os campos e clique em **Salvar contato**.
2. Escreva `Busque Henrique`. Confira o filtro, edite o contato e teste a confirmação de exclusão.
3. Consulte `EMAIL_JA_CADASTRADO` na Ajuda, abra o **KB-001** e siga o roteiro de triagem do conflito. [Procedimento N2](docs/suporte/kb-001-email-duplicado.md)
4. No Compose, saia e abra **Esqueci minha senha**. Solicite o link, abra-o no Mailpit, defina e confirme a nova senha. O link vence em 15 minutos e tem uso único.

## Arquitetura e operação

- **CQRS no backend.** Controllers tratam HTTP e delegam aos comandos e consultas. A escrita passa por repositório e EF Core. Dapper faz leituras parametrizadas e AutoMapper projeta contatos. FluentValidation valida entradas.
- **Autenticação.** O Identity protege as senhas. JWT usa cookie HttpOnly no Vue com antiforgery nas mutações e Bearer para clientes da API. A autorização limita consultas e comandos à conta.
- **Mensageria.** A outbox transacional, o RabbitMQ e o Worker estão ativos no Compose. Na agenda publicada, o Railway usa PostgreSQL no Supabase e entrega e-mails pelo Brevo via HTTPS. [Guia de publicação e diagnóstico](docs/publicacao.md)
- **RAG.** A Ajuda prioriza códigos de erro, combina busca textual e vetorial quando o Gemini está configurado e cita os trechos da base. A Groq é opcional para sintetizar a resposta. [Guia do RAG e teste pelo terminal](docs/suporte/rag.md)

### Manter a demonstração online após o Trial

1. No painel do workspace, selecione **Free** em [Plans](https://railway.com/workspace/plans) quando a opção estiver disponível. Se o Trial já tiver terminado, publique novamente o serviço da `master`. O plano Free custa US$ 0, dispensa cartão e inclui US$ 5 de recursos por mês. [Regras do plano gratuito](https://docs.railway.com/pricing/free-plan)
2. Mantenha a API .NET e o Vue no mesmo serviço Railway, com PostgreSQL no Supabase e Brevo via HTTPS. RabbitMQ e Worker fazem parte da execução local com Docker Compose. O serviço do plano Free pode dormir entre acessos e a primeira resposta pode demorar. Se a franquia acabar, o Railway pausa o serviço até o próximo ciclo. Acompanhe a projeção em [Usage](https://railway.com/workspace/usage). [Limites do Railway](https://docs.railway.com/pricing/free-plan)
3. Depois da transição, verifique `/health/ready`, teste o login e solicite um e-mail de teste. Se o banco estiver pausado por baixa atividade, reative o projeto no painel do Supabase e repita a verificação. [Guia de publicação da agenda](docs/publicacao.md) · [Pausa e restauração do Supabase](https://supabase.com/docs/guides/platform/free-project-pausing)

## Testar

- **Swagger local.** Abra [Swagger](http://localhost:8080/swagger), obtenha o token em `POST /api/sessao/bearer` com a conta fictícia e use **Authorize**.
- **Backend.** Execute `dotnet test --collect "XPlat Code Coverage"` na raiz. O relatório fica em `testes/Agenda.Testes/TestResults`.
- **Frontend.** Em `src/agenda-web`, execute `npm ci`, `npm test` e `npm run build`.
- **Navegador no Compose.** Em `src/agenda-web`, execute `npx playwright-core install chromium` e `node verificar-compose.mjs` com a aplicação local em execução. O [workflow do GitHub Actions](.github/workflows/verificacao.yml) repete o fluxo em SQLite e PostgreSQL e verifica a persistência após reiniciar.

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
