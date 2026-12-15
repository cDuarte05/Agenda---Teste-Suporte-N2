# Especificação da Agenda telefônica

## Escopo e aceite do CRUD

O avaliador pode criar, listar, buscar, consultar por ID, editar e excluir contatos com nome, e-mail e telefone. A interface usa Vue 3 e PrimeVue. A API usa ASP.NET Core em .NET 10. Os exemplos da seção 14 permitem testar a agenda logo após o primeiro acesso.

| Cenário | Resultado esperado |
| --- | --- |
| Criar um contato válido | `POST /api/contatos` retorna 201 com o endereço do recurso em `Location`. |
| Consultar e pesquisar | `GET /api/contatos` aceita busca por nome, e-mail ou telefone e paginação. `GET /api/contatos/{id}` retorna o contato do proprietário. |
| Validar os campos | Nome com 2 a 120 caracteres após remover espaços externos, e-mail válido e telefone compatível com o país. Dados inválidos retornam 400. |
| Editar | `PUT /api/contatos/{id}` retorna 200. Manter o e-mail do próprio contato é permitido. |
| Repetir o e-mail na mesma conta | Retornar 409 com `EMAIL_JA_CADASTRADO`, mesmo com diferença de caixa. Outra conta pode usar o mesmo endereço. |
| Excluir | Após confirmação na interface, `DELETE /api/contatos/{id}` retorna 204. Consultar esse ID depois retorna 404. |
| Proteger a agenda | Sem autenticação, a consulta retorna 401. Consultar, editar ou excluir um ID de outra conta retorna 404. |

[Testes de integração](testes/Agenda.Testes/FluxoDeContatos.cs) · [Triagem do conflito e repasse ao N3](docs/suporte/kb-001-email-duplicado.md)

## 1. Requisitos de Interface e Experiência (Mobile-First)

- **Título da Aplicação:** O título global (`<title>`) e o cabeçalho principal da interface devem ser **"Agenda telefônica"**.
- **Arquitetura Mobile-First:** Todos os componentes de tela devem ser projetados inicialmente para viewports móveis (`360px` a `430px`), escalando para tablet e desktop via breakpoints progressivos.
  - Alvos de toque com altura mínima de `44px`.
  - Ausência total de rolagem horizontal em telas de `360px`.
  - Inputs telefônicos configurados com `inputMode="tel"`.

## 2. Autenticação e Registro por Verificação de E-mail

- **Autenticação:** Suporte a login com conta de e-mail.
- **Fluxo de Registro via Link de E-mail:**
  1. **Solicitação:** O usuário insere o endereço de e-mail na tela de registro e submete.
  2. **Disparo:** O backend gera um token de verificação único, com tempo de expiração definido, e envia um link de confirmação para o e-mail informado apontando para a URL da aplicação (`http://localhost:<PORTA>` no ambiente local).
  3. **Validação e Preenchimento:** Ao acessar o link enviado (ou inserir o token/código no campo de verificação da tela de registro), o sistema valida o token, bloqueia o campo de e-mail como verificado e libera os demais campos do formulário de cadastro (nome, senha e telefone com DDI) para persistência definitiva do usuário.

## 3. Componente de Telefone: Seletor de DDI e Máscara

- **Seletor Interativo de DDI:**
  - Posicionado junto ao campo de telefone, exibindo bandeira e código DDI selecionado (padrão: `+55`).
  - Ao acionar o seletor, abre um painel (Bottom Sheet em mobile / Popover em desktop) oferecendo duas formas de seleção:
    - **Busca por digitação:** Campo de entrada onde o usuário digita o DDI (ex: `55`, `+55`, `351`, `1`) ou nome do país, filtrando a lista e selecionando automaticamente o país correspondente ao DDI digitado.
    - **Seleção por lista rolável:** Lista completa e ordenável com bandeira, nome do país e DDI para navegação e escolha direta.
- **Formatação e Máscara:**
  - Sanitização de entrada permitindo apenas dígitos no valor bruto armazenado.
  - Aplicação automática de máscara visual conforme o DDI ativo:
    - **Brasil (`+55`):** `(99) 99999-9999` para 11 dígitos e `(99) 9999-9999` para 10 dígitos.
    - **Internacional:** Máscara compatível com o padrão do país selecionado e limitação de comprimento máximo (`maxLength`).

## 4. Critérios de Aceitação (Fases 1 a 4 — Sincronizados)

- [x] Título "Agenda telefônica" aplicado em toda a aplicação (`5bd70cb`, `6aa1199`).
- [x] Layout validado em largura `360px`, `375px` e `430px` sem quebra de elementos (`dbe0cec`, `425205d`).
- [x] Fluxo completo de registro: envio do link por e-mail → validação do token/link → liberação e envio do formulário final (`17ec398`, `6aa1199`).
- [x] Seletor de DDI funcional tanto pela digitação do código quanto pela rolagem da lista (`6aa1199`, `7a0e2fc`).
- [x] Máscara de telefone aplicada em tempo real sem permitir caracteres alfabéticos (`6aa1199`).

## 5. Persistência de Contatos Vinculada à Conta do Usuário

- **Isolamento por Usuário:** Cada contato cadastrado possui vínculo obrigatório (`ProprietarioId`) com o usuário autenticado no banco de dados.
- **Ciclo de Sessão:** Ao realizar logout e efetuar login novamente com a mesma conta, a aplicação consulta a API autenticada e restaura integralmente os contatos pertencentes àquele usuário.

## 6. Aba "Meu Perfil" e Otimização de Imagens (Avatares)

- **Navegação Principal:** Aba **"Meu Perfil"** na interface principal (barra inferior no mobile / menu lateral no desktop).
- **Edição de Perfil:** Visualizar e atualizar dados cadastrais (nome, telefone com DDI/máscara, senha e foto de perfil).
- **Foto de Perfil nos Contatos (Com Compressão):**
  - Upload de imagem ao criar ou editar um contato.
  - Redimensionamento e compressão obrigatórios no cliente (via HTML5 `<canvas>` antes do envio) para no máximo `256x256px` em formato **WebP** ou **JPEG** (`~50 KB`), evitando sobrecarga no banco e lentidão na listagem.
  - Exibir avatar com iniciais do nome quando o contato não possuir foto.

## 7. Personalização Visual e Papéis de Parede

- Seletor de **Papéis de Parede predefinidos** (`padrao`, `aurora`, `areia`, `trama`) + upload de **imagem de fundo personalizada** (comprimida via canvas para no máximo `1280px` e `~150 KB`, com camada de contraste legível sobre o fundo para manter a leitura clara dos cards de contatos).
- Persistência da escolha de tema/papel de parede vinculada ao perfil do usuário no banco de dados.

## 8. Entrega Real de E-mail Transacional (Localhost e Produção Pública)

- **Produção no Railway:** Envio pela API transacional do Brevo (`EMAIL_TRANSPORTE=brevo`) ou Resend (`EMAIL_TRANSPORTE=resend`) via HTTPS.
- **Desenvolvimento e testes locais:** MailKit via SMTP com Mailpit no Docker Compose (`EMAIL_TRANSPORTE=smtp`).

### 8.1 Aceite dos e-mails na publicação

Execução em 15/12/2026 na agenda publicada no Railway, com Brevo via HTTPS e uma conta de teste em caixa Gmail. As etapas foram verificadas pela caixa de destino e pela API.

- [x] **Cadastro.** `POST /api/cadastro/solicitacoes` respondeu `202`. O e-mail chegou com link HTTPS para a agenda. `POST /api/cadastro/verificacoes` aceitou o token com `200` e `POST /api/cadastro/conclusoes` criou a conta com `201`.
- [x] **Recuperação.** `POST /api/recuperacao-senha/solicitacoes` respondeu `202`. O Gmail recebeu o link HTTPS para `/reset-password`. A validação respondeu `200` e a redefinição respondeu `204`.
- [x] **Uso único e autenticação após a redefinição.** A validação do token consumido respondeu `400`. O login com a senha anterior respondeu `401` e o login com a nova senha respondeu `204`.

## 9. Máscara na Exibição de Contatos

- Formatador compartilhado de telefone na lista, nos detalhes e na edição (`+55 (19) 99999-9999`), preservando dígitos armazenados e número canônico no link `tel:`.

## 10. Critérios de Aceitação (Fases 5 a 11 — Sincronizados)

- [x] Envio real do link de registro pela API HTTPS do Brevo no Railway e SMTP com MailKit + Mailpit no Docker Compose (`1a887b7`, `efd66a1`, `a47b7f6`, `98441ca`).
- [x] Suporte a PostgreSQL/Supabase e `Location` pública HTTPS (`6bcb61c`, `5626675`, `b99f016`).
- [x] Logout seguido de novo login carregando todos os contatos e preferências salvos daquela conta (`1a447ac`, `7ae99fc`, `d598acf`).
- [x] Aba "Meu Perfil" funcional e upload de avatar/wallpaper comprimidos sem degradar a performance (`1a447ac`, `4ae6311`).
- [x] Ajuda N2 com base Markdown + síntese Groq opcional + cadastro de contato por frase (`fc4e042`, `44db59d`, `9a14d2f`).

## 11. Ajuda de Suporte N2 e Cadastro Assistido

- Na agenda autenticada, permitir consulta à base Markdown por sintomas ou código de erro, exibindo os trechos usados como fontes.
- Usar cliente HTTP em .NET para sintetizar respostas pela Groq quando configurada, validando IDs de fonte no backend e preservando busca local como fallback.
- Pela bolha de Ajuda, extrair nome, e-mail e telefone de uma frase na API .NET e abrir o formulário preenchido para revisão. O CRUD mantém os campos individuais. Uma busca por frase encaminha o termo para a lista da conta autenticada.
- Preservar a bolha modular, as sugestões internas, as fontes expansíveis e a acessibilidade. Validar tamanho e renderizar como texto. A Groq recebe apenas termos da base e trechos de suporte.

### Histórico da refatoração visual

- **Base preservada:** A tag `ux-refatoracao-validada-local` identifica a refatoração visual publicada na branch de revisão.
- **Leveza e Performance Máxima:**
  - Utilizar **PrimeVue 4 (`primevue`)** + **`@primeuix/themes` (Aura)** com imports individuais por componente (tree-shaking), tema customizado (`definePreset`) e CSS modular leve com transições apenas em `transform` e `opacity`.
  - Compressão obrigatória no cliente (`<canvas>`): avatares até `256x256px` (`<= 50 KB`) e papéis de parede até `1280px` (`<= 150 KB`).
  - Busca instantânea com debounce (`250ms`), paginação e `defineAsyncComponent` (lazy loading) para modais, perfil e chat.
- **Coerência Total no Tema Escuro:**
  - `color-scheme: dark` no tema escuro e estilização completa de `<input>`, `<textarea>`, `<select>`, `<option>`, `<optgroup>`, dropdowns, bottom sheets, modais, placeholders, bordas, foco e barras de rolagem (`scrollbar-color`).
  - Camada sutil de contraste (`backdrop-filter: blur(8px)` + overlay calibrado) sobre todos os papéis de parede.
  - **Fluxo "Esqueci a senha":** O link atual usa `/reset-password?token=...`. A seção 12 detalha a validação e o consumo do token.
- **Widget de Chat Flutuante de Ajuda (Estilo IFConnect):**
  - Bolha flutuante discreta e acessível abrindo painel modular em Vue (`ChatAjudaFlutuante`, `ChatAjudaCabecalho`, `ChatAjudaMensagens`, `ChatAjudaSugestoes`, `ChatAjudaEntrada`).
  - Remoção completa da mensagem bloqueante antiga (`"Descreva o problema sem endereços, telefones ou credenciais."`) e do exemplo sem contexto (`"Ex. Meu link de cadastro expirou"`), oferecendo sugestões rápidas reais da agenda e fluxo assistido.

## 12. Recuperação de Senha ("Esqueci a senha")

1. Adicionar **Esqueci minha senha** no login.
2. Responder de forma uniforme à solicitação por e-mail, independentemente de a conta existir. Para conta elegível, gerar com `RandomNumberGenerator` um token opaco de 32 bytes, de uso único e válido por 15 minutos. Enviar o link `${APP_BASE_URL}/reset-password?token=<TOKEN>` pelo transporte da seção 8, com fila no Compose e envio direto via Brevo na agenda publicada.
3. Ao abrir o link, validar o token antes de liberar **Nova senha** e **Confirmar nova senha**. Usar FluentValidation para conferir os campos. Consumir o token na mesma transação em que a senha é redefinida. Links inválidos, expirados ou usados devem orientar a solicitar outro.

## 13. Requisitos de Arquitetura, Engenharia e Diferenciais Técnicos

- **Backend .NET.** Usar Controllers, Services, Repositories, Interfaces e DI nativa. Aplicar CQRS com EF Core nos Commands e Dapper nas Queries. Centralizar regras no domínio/aplicação, validar Commands e DTOs com FluentValidation e usar AutoMapper para mapeamento de objetos.
- **Segurança e documentação.** Autenticar com JWT, usar o hash de senhas do Identity e proteger operações privadas com isolamento por `userId`. Documentar rotas, payloads, respostas e autenticação `Authorization: Bearer <token>` em Swagger/OpenAPI.
- **Mensageria.** No Docker Compose, enfileirar os e-mails de verificação e recuperação com RabbitMQ e processá-los em um Worker com retentativas e tratamento de falhas. O aceite integrado usa MailKit e Mailpit. A demonstração publicada usa envio direto pelo adaptador Brevo HTTPS, conforme a seção 8. O provisionamento da fila no Railway é uma evolução opcional registrada em `tasks.md`.
- **Frontend Vue.** Manter componentes separados para widget de ajuda, DDI e máscara, contatos, Meu Perfil, papel de parede e fluxos de autenticação.
- **Testes.** Usar xUnit com Moq e FluentAssertions para cobrir regras, handlers, validadores, serviços e isolamento. Usar Vitest e Vue Test Utils para máscara/DDI, formulários e widget de ajuda.
- **Containers.** Manter build multi-stage em Dockerfile e orquestrar API, frontend, banco e RabbitMQ no `docker-compose.yml`, incluindo Worker e caixa de e-mail de teste. A demonstração em Compose deve funcionar sem chaves de SaaS.

### 13.1 Aceite da recuperação de conhecimento

- Recuperar pelos códigos exatos com prioridade e usar busca lexical como modo local. Quando Gemini estiver configurado, combinar ranking textual e vetorial e invalidar a versão do índice se a base mudar.
- Apresentar até três trechos da base e validar as fontes indicadas pela Groq. Sem evidência, orientar a reformular. Na falha do provedor, manter a busca local e os artigos.
- Enviar aos provedores somente termos filtrados e conteúdo público da base, com diagnóstico por status e duração. Os dados de criação e busca de contatos permanecem na agenda.

## 14. Demonstração para avaliação

- No Windows, disponibilizar `Iniciar-Agenda.bat` para iniciar os serviços pelo Docker Compose e abrir a agenda após a API responder.
- No Compose de demonstração, criar a conta local **Henrique Suporte N2** com e-mail, telefone e senha fictícios. Inserir os exemplos na criação da conta para preservar as edições e exclusões nos reinícios.
- Após o cadastro por e-mail, criar cinco contatos fictícios na própria agenda do novo usuário, na mesma transação da conclusão. Usar endereços `example.com` e telefones de exemplo. Cada usuário pode alterar e excluir seus contatos com o CRUD habitual.
