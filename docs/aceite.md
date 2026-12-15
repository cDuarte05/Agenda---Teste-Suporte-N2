# Critérios de aceite

A tabela define como verificar cada requisito do recrutador.

| Item | Evidência esperada |
|---|---|
| .NET e Vue | Criar, consultar, editar e excluir um contato na interface. |
| Validações | Casos com campos vazios, telefone inválido, duplicidade e edição do próprio registro. |
| Padrões de projeto | Controller, comandos e consultas, repositório específico e injeção de dependência. |
| EF Core | Migration versionada, índice único e teste com banco relacional temporário. |
| Bibliotecas auxiliares | FluentValidation com testes de limites e regras por campo, Dapper nas consultas e AutoMapper na projeção de contatos. |
| Swagger | Executar criação autenticada e observar resposta de conflito documentada. |
| Organização | Revisar responsabilidades, convenções em português e dependências utilizadas. |
| Cobertura de backend | Relatório do Coverlet e testes xUnit de validação e integração HTTP. |
| Componentes Vue | Reutilizar formulário, tabela, busca e confirmação de exclusão. |
| CQRS | Demonstrar fluxo de escrita separado da projeção de leitura. |
| Autenticação | Verificar 401 sem sessão, antiforgery na escrita e isolamento entre duas contas. |
| Testes frontend | Vitest e Vue Test Utils cobrindo formulário, confirmação e estados de erro. |
| Dockerfile | Executar Compose em clone limpo, anotar tempo de início e verificar persistência após reinício. |
| RabbitMQ | Solicitar com o broker indisponível e conferir a entrega após iniciar RabbitMQ e Worker. |
| Suporte N2 | Reproduzir e diagnosticar 409 com o procedimento KB-001. |

## Resultado da revisão

| Escopo | Situação |
|---|---|
| CRUD .NET e Vue, regras de negócio, padrões, EF Core, FluentValidation, Swagger e componentes | Implementados. A API usa .NET 10 e a interface usa Vue 3 e PrimeVue. |
| Testes | 45 testes de backend e 22 de frontend passaram na revisão. O Coverlet reportou 62,07% de linhas e 53,57% de ramos na API. O build do frontend passou. A avaliação optativa com Gemini real roda separadamente. |
| Diferenciais | CQRS com EF Core e Dapper, JWT e isolamento, testes de frontend, Dockerfile multi-stage e RabbitMQ com Worker no Compose. A recuperação da fila foi verificada após indisponibilidade. |
| Spec §§ 1, 3 e 9 | Título, layout responsivo, pop-up de DDI, busca, máscaras e formatação na lista implementados. O roteiro automatizado mede larguras de 360 a 1024 px. O roteiro passou no clone limpo e no GitHub Actions. Códigos compartilhados, como `+1`, exibem as opções para escolha. |
| Spec §§ 2 e 8 | Cadastro e novo login confirmados pelo responsável no ambiente publicado. Após ajustar o Brevo, o novo envio chegou ao Gmail e liberou o formulário em outra sessão. O Compose usa MailKit e Mailpit e o Railway usa a API HTTPS do Brevo. A seção 8 da especificação descreve os dois transportes. |
| Spec §§ 5 a 7 | Contatos e preferências por conta, Meu Perfil, troca de senha, avatar e fundo com compressão via Canvas implementados. A persistência após novo login e reinício foi confirmada no roteiro de navegador. |
| Spec § 11 | Ajuda e cadastro por frase validados no navegador com Compose. Gemini e Groq em produção responderam com os artigos KB-004 e KB-007. |
| Spec §§ 12 e 13 | Reset de 15 minutos, JWT com revogação, Swagger Bearer e mensageria verificados na suíte e no Compose. A publicação usa envio direto via Brevo. |

O fluxo completo com Docker Compose passou em clone limpo com SQLite e Mailpit. No GitHub Actions, as matrizes SQLite e PostgreSQL passaram, incluindo a verificação no navegador após o reinício. [Execução do GitHub Actions](https://github.com/cDuarte05/Agenda---Teste-Suporte-N2/actions/runs/49615849604)

A verificação npm das dependências de produção reportou zero alertas. O RAG de suporte é um diferencial e mantém a consulta aos artigos quando a geração está indisponível.

## Casos de uso prioritários

1. **Cadastrar e localizar.** Na conta local analista@example.com, abrir Novo contato, preencher, salvar e localizar por nome, e-mail e telefone.
2. **Editar em tela estreita.** Em 360 px, buscar, editar e salvar sem rolagem horizontal da página. Recarregar e conferir persistência.
3. **Corrigir um conflito.** Enviar um e-mail já cadastrado com caixa diferente. Confirmar 409, foco acessível no campo, dados preservados e existência de apenas um registro. Editar o telefone do próprio contato deve retornar 200.
4. **Excluir com intenção.** Abrir a confirmação por teclado, conferir o nome e cancelar. Reabrir, confirmar e verificar que a lista foi atualizada.
5. **Proteger outra agenda.** Entrar com uma segunda conta, consultar ou alterar o id da primeira e verificar 404. Confirmar que a segunda conta pode cadastrar o mesmo e-mail na própria agenda.
6. **Investigar como N2.** Copiar o identificador de um conflito, localizar o evento técnico pelo identificador e seguir a orientação do artigo.

Na avaliação do RAG, o artigo esperado apareceu entre os três primeiros em 9 de 12 consultas textuais e em 12 de 12 com Gemini. O repertório de perguntas fictícias está no [guia do RAG](suporte/rag.md).
