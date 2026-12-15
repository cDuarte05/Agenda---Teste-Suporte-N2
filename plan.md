# Plano SDD · Agenda telefônica

**Estado** — proposta para aprovação. A implementação depende da aprovação deste plano e de [tasks.md](tasks.md). A fonte dos requisitos é [spec.md](spec.md).

## 1. Inspeção do estado atual

| Área | Evidência |
|---|---|
| Localhost | `127.0.0.1:8080` respondeu 200 na página, em `/health/ready` e no Swagger. O HTML ainda exibe “Agenda N2” e a lista retornou 401 sem sessão. |
| Frontend | Vue, TypeScript e PrimeVue. `Agenda.vue` coordena a tela principal e `AcessoDaAgenda.vue` controla o login. O CSS aplica ajustes móveis em uma media query. Há ações pequenas na lista e o telefone usa `type="tel"`, sem seletor ou máscara. |
| API e sessão | ASP.NET Core Identity com cookie, `X-CSRF-TOKEN` e endpoints para entrar e sair. O Swagger da instância atual não contém rotas de cadastro. |
| Banco | EF Core com SQLite e migrations. O Compose aponta para `/dados/agenda.db` em volume nomeado. A sonda confirma conectividade na instância local. O modelo e o caminho do volume foram verificados no código e no Compose, sem ler registros do banco em execução. |
| E-mail | A configuração inspecionada contém Identity e contas fictícias. O Compose e a API ainda não têm SMTP, serviço de entrega, verificação ou perfil de registro pendente. |

## 2. Registro e entrega de e-mail

Manter Identity como fonte de autenticação e acrescentar o fluxo em `CadastroController` e `ServicoDeCadastro`. Persistir `RegistroPendente` no SQLite com e-mail normalizado, hash do token, expiração UTC e estado. Usar um token opaco aleatório por solicitação, validade inicial de 30 minutos, consumo único e invalidação por reenvio bem-sucedido. O perfil do usuário e a senha entram no Identity somente na conclusão. Salvar o telefone após a mesma validação usada no contato.

O link aponta para a origem configurada da aplicação e carrega o token no fragmento, como `http://localhost:8080/?cadastro=verificar#token=…`. O frontend retira o token da URL com `history.replaceState` e valida em POST. O mesmo token pode ser colado manualmente. O GET só abre a página, inclusive quando acessado por pré-visualizadores de e-mail. Após verificar, emitir uma autorização de conclusão opaca, de uso único e duração curta em cookie HTTP-only. O backend determina o e-mail a partir dessa autorização. O formulário mostra o valor verificado em modo somente leitura.

Concluir na mesma transação que cria a conta confirmada e consome a autorização. Restringir a unicidade pelo e-mail normalizado no Identity. Manter antiforgery em cada POST e limitar solicitações por IP e e-mail. Usar resposta pública uniforme para endereço novo ou já cadastrado. Evitar registrar token, link completo, corpo e endereço. Exibir um erro genérico quando o transporte estiver indisponível, com detalhes operacionais sanitizados nos logs. Testar expiração com relógio injetável.

Injetar `IEnviadorDeEmail` com adaptador SMTP configurável. Para validar o desafio sem credenciais externas, o Compose de demonstração sobe a aplicação e uma caixa SMTP local Mailpit em um comando. Expor a interface da caixa no loopback em `localhost:8025`. Em outro ambiente, configurar remetente, origem pública, servidor e credenciais por variáveis de ambiente. O servidor compõe o link a partir de configuração e o usuário aponta para o destinatário que digitou. Nenhum e-mail real faz parte da verificação desta fase.

```mermaid
sequenceDiagram
    participant V as Vue
    participant A as API
    participant B as SQLite
    participant M as SMTP
    V->>A: Solicitar com e-mail
    A->>B: Registrar desafio com hash e prazo
    A->>M: Enviar link de verificação
    V->>A: Verificar token do link ou da entrada manual
    A->>B: Validar e consumir desafio
    A-->>V: E-mail verificado e cookie de conclusão
    V->>A: Enviar nome, senha e telefone
    A->>B: Criar conta confirmada e consumir autorização
    A-->>V: Cadastro concluído e ação de entrar
```

## 3. Componentes mobile-first

| Componente | Responsabilidade |
|---|---|
| `CabecalhoDaAplicacao.vue` | Exibir “Agenda telefônica” no cabeçalho global. Aplicar o mesmo título ao HTML. |
| `CadastroDaAgenda.vue` | Coordenar solicitação, token manual ou recebido pelo link, confirmação e formulário final. |
| `CampoTelefone.vue` | Expor `{ paisIso, numeroNacional }` com dígitos e país. Cuidar do rótulo, máscara, colagem, cursor, `inputMode="tel"` e acessibilidade. Reutilizar em cadastro, criação e edição de contato. |
| `SeletorDdi.vue` | Exibir bandeira, nome acessível e DDI. Usar o mesmo conteúdo de busca e lista no painel inferior móvel e no popover de desktop. Restaurar foco ao fechar. |

Começar pelo layout de 360 a 430 px. Empilhar campos e ações, limitar painéis à largura útil, permitir quebra em e-mails longos e aplicar 44 px aos controles interativos. Expandir a composição progressivamente para tablet e desktop. Validar a agenda, o cadastro e o seletor a 360, 375 e 430 px, com teclado e toque.

Usar metadados de numeração mantidos por biblioteca, com formatação progressiva no cliente e validação no backend. Ordenar países pelo nome em português e permitir ordenação alternativa por DDI. Buscar nome com ou sem acento ou código com ou sem `+`. Selecionar automaticamente somente uma correspondência exata e inequívoca de DDI. Para `+1`, manter a lista de países que compartilham o código e pedir uma escolha. Fixar limite nacional pelo país e limite absoluto de 15 dígitos incluindo DDI. Preservar a digitação e seleção ao inserir ou remover dígitos no meio do número.

Gravar telefone com dígitos de DDI e número nacional, mais o país ISO. Aplicar migration para contatos existentes convertendo `+55…` em dígitos e país `BR`. Manter a representação de resposta `telefone` com `+` por compatibilidade, acrescentando `paisTelefone`. Durante a transição, aceitar o formato brasileiro legado quando o país estiver ausente. Seguir validando unicidade de e-mail e isolamento por proprietário.

## 4. Rotas e contratos propostos

| Método e rota | Entrada | Resultado |
|---|---|---|
| `GET /?cadastro=verificar` | Token no fragmento opcional | Shell Vue com formulário de verificação ou processamento do link. |
| `GET /api/sessao/token` | Cookie antiforgery existente, quando houver | 200 com `token` para `X-CSRF-TOKEN`. |
| `POST /api/cadastro/solicitacoes` | `{ email }` | 202 genérico. Entrada inválida gera 400, limite gera 429 e serviço indisponível gera 503. |
| `POST /api/cadastro/verificacoes` | `{ token }` | 200 com `{ email, expiraEm }` e cookie temporário. Token expirado, inválido ou consumido gera 400 com código comum. |
| `POST /api/cadastro/conclusoes` | `{ nome, senha, telefone: { paisIso, numeroNacional } }` e cookie temporário | 201 ao criar a conta e invalidar a autorização. 400 para dados inválidos, 401 quando a autorização não é válida e 409 em conflito concorrente, sem expor outra conta. |
| `POST /api/sessao/entrar` | `{ email, senha }` | Preservar o login por e-mail. Contas novas entram após confirmação. Ajustar as contas fictícias existentes com migration ou inicialização idempotente. |
| `POST /api/contatos` e `PUT /api/contatos/{id}` | `{ nome, email, telefone, paisTelefone? }` | Preservar status do CRUD. Quando houver país, enviar telefone canônico e confrontá-lo com o país escolhido. |

Rotas de cadastro seguem ProblemDetails com código e `traceId`. A página volta ao login após completar o cadastro. Renovar o token antiforgery após mudança de sessão.

## 5. RAG

O pedido menciona RAG, e a especificação entregue descreve interface, registro e telefone. Para planejamento, conservar o uso definido anteriormente para suporte N2. Receber código de erro conhecido, recuperar artigos versionados por código e oferecer orientação com referência aos artigos. Uma etapa futura pode sintetizar os trechos com um modelo e usar a busca documental como contingência. Definir critérios próprios de recuperação, fontes e casos sem resposta antes de implementar o RAG.

## 6. Decisões para aprovação

- Caixa SMTP local no Compose para permitir a demonstração completa sem serviço externo.
- Validade de 30 minutos para o link. Em DDI compartilhado, exigir escolha explícita.
- Seletor compartilhado entre perfil e contatos, com migration dos números brasileiros existentes.
- RAG de suporte com especificação própria. As tarefas desta fase abrangem o que foi descrito em `spec.md`.
