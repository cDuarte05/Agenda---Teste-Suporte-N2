# Agenda N2

Agenda telefônica para o desafio técnico de Suporte N2. Cada usuário pode cadastrar, buscar, editar e excluir seus contatos. O projeto também demonstra como investigar uma falha de cadastro e preparar um repasse ao N3.

**Estado atual** — arquitetura e critérios de aceite definidos para a primeira implementação. A aplicação ainda está em planejamento.

## Execução prevista

Com Docker Compose ativo, execute na raiz do repositório e abra `http://localhost:8080`.

```cmd
docker compose up --build
```

O cenário padrão prevê uma aplicação, dados de demonstração e um volume para a agenda. O roteiro será verificado a partir de um clone limpo quando o Compose estiver implementado.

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
