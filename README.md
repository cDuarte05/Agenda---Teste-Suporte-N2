# Agenda telefônica

[Abrir a agenda publicada](https://agenda-teste-suporte-n2-production.up.railway.app/) · [Publicação com Railway, Supabase e Brevo](docs/publicacao.md)

Agenda telefônica para o desafio técnico de Suporte N2. Cada usuário pode cadastrar, buscar, editar e excluir seus contatos. O projeto também demonstra como investigar uma falha de cadastro e preparar um repasse ao N3.

Agenda com ASP.NET Core em .NET 10, Vue 3, PrimeVue, EF Core e Swagger. Inclui cadastro por e-mail, ajuda N2 com base de conhecimento e preenchimento de contatos por frase.

## Roteiro rápido de avaliação

**Online.** Abra a [agenda publicada](https://agenda-teste-suporte-n2-production.up.railway.app/), clique em **Criar conta** e confirme o link enviado ao seu e-mail. Conclua o cadastro e entre com a senha escolhida.

**Local.** Na raiz do repositório, execute `docker compose up --build` e abra a [agenda local](http://localhost:8080). Entre com `analista@example.com` e a senha fictícia `Agenda-N2!2026`. O modo local funciona sem chaves de serviços externos. Para testar a criação de conta localmente, consulte o [Mailpit](http://localhost:8025).

### Testar a ajuda N2

1. Abra **Ajuda**, digite `Meu link de cadastro expirou` e clique em **Consultar ajuda**.
2. Confira se aparece o artigo **KB-002 | Link de cadastro expirado ou inválido**. Abra a fonte **Solicitar um novo link** para ler o trecho que sustenta a orientação.
3. Para testar a busca por código de erro, consulte `EMAIL_JA_CADASTRADO` e confira o **KB-001**. Para reproduzir o conflito e preparar um repasse ao N3, siga o [procedimento de suporte](docs/suporte/kb-001-email-duplicado.md).

A busca textual em .NET consulta os artigos Markdown em `docs/suporte`. Com `GROQ_API_KEY` configurada no servidor, a Groq sintetiza a resposta e a API valida as fontes citadas. Quando a síntese está indisponível, a agenda mostra os trechos recuperados. O modelo é configurável por `GROQ_MODELO`.

### Testar o cadastro por frase

1. Abra **Contatos → Novo contato → Preencher por frase**.
2. Digite `Adicione Henrique com número (11) 98765-4321 e e-mail henrique@example.com` e clique em **Preencher formulário**. Confira o nome, o e-mail, o DDI e a máscara do telefone nos campos.
3. Clique em **Salvar contato**. Busque pelo nome ou e-mail, recarregue a página e confira se o contato continua na lista. Use **Editar** e **Excluir** para completar o teste do CRUD.

A API .NET extrai os dados da frase no próprio servidor. O botão **Salvar contato** grava o registro com as mesmas validações do formulário manual.

## Avaliar a API

Com o SDK .NET 10, inicie o perfil local de demonstração.

```cmd
dotnet run --project src/Agenda.Api --no-launch-profile -- --Demonstracao=true --urls=http://localhost:8080
```

Abra `http://localhost:8080/swagger`. Em `POST /api/sessao/entrar`, use `analista@example.com` ou `revisor@example.com`, ambas com a senha fictícia `Agenda-N2!2026`. Depois, execute as rotas de contatos na mesma página. A interface do Swagger solicita o token antiforgery para operações de escrita.

```cmd
dotnet test --collect "XPlat Code Coverage"
```

Os testes usam SQLite temporário e aplicam as mesmas migrations da API. O relatório Cobertura fica em `testes/Agenda.Testes/TestResults`.

## Executar a agenda

Com Docker Compose ativo, execute na raiz do repositório e abra `http://localhost:8080`.

```cmd
docker compose up --build
```

Entre com `analista@example.com` ou `revisor@example.com`, ambas com a senha fictícia `Agenda-N2!2026`. O Compose configura um volume nomeado para preservar a agenda após reiniciar e mantém a porta acessível pela máquina local.

Para criar uma conta, clique em **Criar conta**, informe um endereço fictício como `pessoa@example.com` e abra a caixa [Mailpit](http://localhost:8025). Abra o link do e-mail ou cole o código no formulário. Após a verificação, informe nome, senha e telefone. O link é de uso único e expira em 30 minutos.

Para enviar e-mail real com MailKit, copie `.env.example` para `.env` e configure `SMTP_HOST`, `SMTP_PORT`, `SMTP_USER`, `SMTP_PASS`, `SMTP_FROM`, `SMTP_SECURITY` e `APP_BASE_URL`. Na publicação atual, o Railway usa a API HTTPS do Brevo. Consulte o guia acima para configurar o remetente, os segredos e a URL de cadastro. Para o Compose padrão, mantenha os valores locais do exemplo. Guarde as credenciais no ambiente do servidor.

Em **Meu Perfil**, edite seus dados e senha, escolha um tema ou papel de parede e envie uma foto. As preferências e imagens pertencem à conta autenticada. Avatares são comprimidos no navegador a até 256 px e 50 KB. Fundos personalizados usam até 1280 px e 150 KB. A agenda formata números já cadastrados na lista e preserva o número canônico ao chamar.

O fluxo automatizado com Compose em execução pode ser repetido em `src/agenda-web`: rode `npm ci`, `npx playwright-core install chromium` e `node verificar-compose.mjs`.

Para desenvolver a interface localmente, inicie a API pelo comando acima. Em outro terminal, execute `npm ci` e `npm run dev` em `src/agenda-web`. Abra `http://localhost:5173`. Na mesma pasta, `npm test` executa os testes de componentes e `npm run build` verifica a tipagem e gera o build.

## Documentação

- [Arquitetura, contrato e decisões](docs/arquitetura.md)
- [Especificação formal](spec.md), [plano de implementação](plan.md) e [tarefas](tasks.md)
- [Matriz do desafio e casos de uso](docs/aceite.md)
- [Procedimento N2 para e-mail duplicado](docs/suporte/kb-001-email-duplicado.md)

## Convenções de contribuição

Usar português nos nomes de domínio, componentes, rotas de negócio, mensagens, testes e documentação. Escrever identificadores sem acentos e manter os nomes impostos pelos frameworks. Preferir funções com uma responsabilidade, nomes que expressem intenção e comentários pontuais para explicar decisões incomuns.

Usar Conventional Commits com mensagens em português. O tipo padronizado para uma nova função é `feat`.

| Tipo | Exemplo |
|---|---|
| `feat` | `feat(contatos): permitir edição de telefone` |
| `fix` | `fix(contatos): preservar formulário após conflito` |
| `docs` | `docs(arquitetura): definir contrato de contatos` |
| `test` | `test(contatos): verificar isolamento entre agendas` |
| `refactor` | `refactor(frontend): extrair formulário de contato` |
| `build` | `build(docker): empacotar API e frontend` |
| `ci` | `ci: executar testes no GitHub Actions` |
