# KB-001 | A agenda informa que o e-mail já está cadastrado
Busca: duplicidade duplicado mesmo repetido maiúsculas conflito duplicar

**Estado** — validado no fluxo de contatos.

**Aplica-se a** — criação e edição de contatos com HTTP 409 e código `EMAIL_JA_CADASTRADO`.

## Orientação ao usuário

O e-mail informado já pertence a outro contato na sua agenda. Mantenha o formulário aberto e confira o endereço. Se precisar pesquisar na agenda, use outra janela e entre com a mesma conta. Se o cadastro existente for da mesma pessoa, atualize esse cadastro. Se o endereço estiver incorreto, corrija-o no formulário e tente salvar novamente.

Se duas pessoas usam a mesma caixa de e-mail, registre a necessidade para análise da regra de negócio. Evite inventar endereços ou apagar cadastros para contornar a validação.

## Reprodução em ambiente de teste

1. Entre na conta fictícia A e crie Ana Lima com `ana@example.com` e `(11) 98765-4321`. Espere HTTP 201.
2. Tente criar outro contato válido com ` ANA@EXAMPLE.COM `. Espere 409 e mensagem no campo de e-mail. Verifique que os demais campos permanecem preenchidos.
3. Pesquise por `ana@example.com`. Deve haver um único resultado na conta A.
4. Edite somente o telefone de Ana. Espere HTTP 200. A verificação de duplicidade deve ignorar o próprio registro.
5. Na conta fictícia B, confirme que Ana não aparece e que é possível cadastrar o mesmo e-mail. A regra se restringe à agenda do proprietário.

## Triagem N2

- Confirme operação, horário com fuso, versão, ambiente, status HTTP, código e traceId. Oriente o usuário a compartilhar apenas o identificador do erro.
- Localize o evento pelo traceId. Confira se a operação foi criação ou edição. Não solicite token, conteúdo integral da requisição ou cópia da agenda.
- Se o registro já existe na mesma agenda e é outro contato, explique a regra. Se a mesma criação ocorreu duas vezes, confira se houve um 201 antes do 409.
- Se o conflito ocorrer ao editar o próprio registro sem mudar o e-mail, ou se a busca não localizar o registro após remover filtros, reproduza com dados fictícios e encaminhe ao N3.
- Se aparecer um contato de outra conta, interrompa a reprodução com dados reais e acione o fluxo interno de segurança. Não inclua dados pessoais no relato.

## Modelo de repasse ao N3

~~~text
Resumo — Edição do próprio telefone retorna EMAIL_JA_CADASTRADO.
Ambiente e versão — [preencher]
Ocorrência e fuso — [preencher]
Impacto — [operação bloqueada, frequência, abrangência]
Reprodução — KB-001, etapas 1 a 4, com dados fictícios.
Esperado — HTTP 200 e telefone atualizado.
Observado — [status e código reais]
Evidência — [traceId e trecho sanitizado do log]
Verificações N2 — [filtros, repetição, resultado em conta de teste]
Contorno e retorno combinado — [preencher]
~~~

## Encerramento

Confirme com o usuário que o contato correto pode ser localizado e atualizado. Registre a solução aplicada, o resultado e eventual necessidade de revisão deste artigo.
