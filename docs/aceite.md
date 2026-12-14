# Critérios de aceite

Todos os itens estão planejados. Na entrega, cada requisito deve apontar para um teste, um comando executado ou um roteiro reproduzível.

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

## Casos de uso prioritários

1. **Cadastrar e localizar.** Em uma agenda vazia, abrir Novo contato, preencher, salvar e localizar por nome, e-mail e telefone.
2. **Editar em tela estreita.** Em 360 px, buscar, editar e salvar sem rolagem horizontal da página. Recarregar e conferir persistência.
3. **Corrigir um conflito.** Enviar um e-mail já cadastrado com caixa diferente. Confirmar 409, foco acessível no campo, dados preservados e existência de apenas um registro. Editar o telefone do próprio contato deve retornar 200.
4. **Excluir com intenção.** Abrir a confirmação por teclado, conferir o nome e cancelar. Reabrir, confirmar e verificar que a lista foi atualizada.
5. **Proteger outra agenda.** Entrar com uma segunda conta, consultar ou alterar o id da primeira e verificar 404. Confirmar que a segunda conta pode cadastrar o mesmo e-mail na própria agenda.
6. **Investigar como N2.** Copiar o identificador de um conflito, localizar o evento técnico pelo identificador e seguir a orientação do artigo.

A primeira implementação percorre cadastro e listagem da API à interface. Em seguida, fecha o CRUD, as validações, os testes e a execução com Docker. As extensões entram após a verificação desse percurso.
