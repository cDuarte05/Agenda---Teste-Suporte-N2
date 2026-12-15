# Critérios de aceite

A tabela define como verificar cada requisito do recrutador.

| Item | Evidência esperada |
|---|---|
| .NET e Vue | Criar, consultar, editar e excluir um contato na interface. |
| Validações | Casos com campos vazios, telefone inválido, duplicidade e edição do próprio registro. |
| Padrões de projeto | Controller, comandos e consultas, repositório específico e injeção de dependência. |
| EF Core | Migration versionada, índice único e teste com banco relacional temporário. |
| Biblioteca auxiliar | FluentValidation com testes de limites e regras por campo. |
| Swagger | Executar criação autenticada e observar resposta de conflito documentada. |
| Organização | Revisar responsabilidades, convenções em português e dependências utilizadas. |
| Cobertura de backend | Relatório do Coverlet e testes xUnit de validação e integração HTTP. |
| Componentes Vue | Reutilizar formulário, tabela, busca e confirmação de exclusão. |
| CQRS | Demonstrar fluxo de escrita separado da projeção de leitura. |
| Autenticação | Verificar 401 sem sessão, antiforgery na escrita e isolamento entre duas contas. |
| Testes frontend | Vitest e Vue Test Utils cobrindo formulário, confirmação e estados de erro. |
| Dockerfile | Executar Compose em clone limpo, anotar tempo de início e verificar persistência após reinício. |
| RabbitMQ | Quando implementado, cadastrar com broker indisponível e verificar entrega única após recuperação. |
| Suporte N2 | Reproduzir e diagnosticar 409 com o procedimento KB-001. |

## Resultado da revisão

| Escopo | Situação |
|---|---|
| CRUD .NET e Vue, regras de negócio, padrões, EF Core, FluentValidation, Swagger e componentes | Implementados. A API usa .NET 10 e a interface usa Vue 3 e PrimeVue. |
| Testes | 35 testes de backend e 4 de frontend passaram. O Coverlet reportou 62,5% de linhas e 48,3% de ramos na API. O build do frontend passou. |
| Diferenciais | CQRS, autenticação e isolamento por usuário, testes de frontend e Dockerfile implementados. RabbitMQ segue opcional. |
| Spec §§ 1, 3 e 9 | Título, layout responsivo, pop-up de DDI, busca, máscaras e formatação na lista implementados. O roteiro automatizado mede larguras de 360 a 1024 px. O roteiro passou no clone limpo e no GitHub Actions. Códigos compartilhados, como `+1`, exibem as opções para escolha. |
| Spec §§ 2 e 8 | Cadastro e novo login confirmados pelo responsável no ambiente publicado. Após ajustar o Brevo, o novo envio chegou ao Gmail e liberou o formulário em outra sessão. O Compose usa MailKit e Mailpit e o Railway usa a API HTTPS do Brevo. A seção 8 da especificação descreve os dois transportes. |
| Spec §§ 5 a 7 | Contatos e preferências por conta, Meu Perfil, troca de senha, avatar e fundo com compressão via Canvas implementados. A persistência após novo login e reinício foi confirmada no roteiro de navegador. |
| Spec § 11 | Ajuda com fontes do KB-002 e contato salvo por frase verificados no navegador em produção. O roteiro do Compose cobre ajuda sem chave e cadastro por frase. |

O fluxo completo com Docker Compose passou em clone limpo com SQLite e Mailpit. No GitHub Actions, as matrizes SQLite e PostgreSQL passaram, incluindo a verificação no navegador após o reinício. [Execução do GitHub Actions](https://github.com/cDuarte05/Agenda---Teste-Suporte-N2/actions/runs/49466730853)

A verificação npm das dependências de produção reportou zero alertas. O RAG de suporte é um diferencial e mantém a consulta aos artigos quando a geração está indisponível.

## Casos de uso prioritários

1. **Cadastrar e localizar.** Em uma agenda vazia, abrir Novo contato, preencher, salvar e localizar por nome, e-mail e telefone.
2. **Editar em tela estreita.** Em 360 px, buscar, editar e salvar sem rolagem horizontal da página. Recarregar e conferir persistência.
3. **Corrigir um conflito.** Enviar um e-mail já cadastrado com caixa diferente. Confirmar 409, foco acessível no campo, dados preservados e existência de apenas um registro. Editar o telefone do próprio contato deve retornar 200.
4. **Excluir com intenção.** Abrir a confirmação por teclado, conferir o nome e cancelar. Reabrir, confirmar e verificar que a lista foi atualizada.
5. **Proteger outra agenda.** Entrar com uma segunda conta, consultar ou alterar o id da primeira e verificar 404. Confirmar que a segunda conta pode cadastrar o mesmo e-mail na própria agenda.
6. **Investigar como N2.** Copiar o identificador de um conflito, localizar o evento técnico pelo identificador e seguir a orientação do artigo.

A primeira implementação percorre cadastro e listagem da API à interface. Em seguida, fecha o CRUD, as validações, os testes e a execução com Docker. As extensões entram após a verificação desse percurso.
