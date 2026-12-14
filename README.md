# Agenda N2

Agenda telefônica para o desafio técnico de Suporte N2. Cada usuário pode cadastrar, buscar, editar e excluir seus contatos. O projeto também demonstra como investigar uma falha de cadastro e preparar um repasse ao N3.

**Estado atual** — CRUD de contatos com Vue, PrimeVue, persistência em SQLite, autenticação, Swagger e testes. A aplicação inclui configuração de execução com Docker Compose.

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

Para desenvolver a interface localmente, inicie a API pelo comando acima. Em outro terminal, execute `npm ci` e `npm run dev` em `src/agenda-web`. Abra `http://localhost:5173`. Na mesma pasta, `npm test` executa os testes de componentes e `npm run build` verifica a tipagem e gera o build.

## Documentação

- [Arquitetura, contrato e decisões](docs/arquitetura.md)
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
