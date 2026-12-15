# Specification: Agenda telefônica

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
  2. **Disparo:** O backend/provedor de autenticação gera um token de verificação único, com tempo de expiração definido, e envia um link de confirmação para o e-mail informado apontando para a URL da aplicação (`http://localhost:<PORTA>` no ambiente local).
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

## 4. Critérios de Aceitação

- [ ] Título "Agenda telefônica" aplicado em toda a aplicação.
- [ ] Layout validado em largura `375px` sem quebra de elementos.
- [ ] Fluxo completo de registro: envio do link por e-mail → validação do token/link → liberação e envio do formulário final.
- [ ] Seletor de DDI funcional tanto pela digitação do código quanto pela rolagem da lista.
- [ ] Máscara de telefone aplicada em tempo real sem permitir caracteres alfabéticos.


## 5. Persistência de Contatos Vinculada à Conta do Usuário
- **Isolamento por Usuário:** Cada contato cadastrado deve possuir vínculo obrigatório (`userId`) com o usuário autenticado no banco de dados.
- **Ciclo de Sessão:** Ao realizar logout e efetuar login novamente com a mesma conta, a aplicação deve consultar a API autenticada e restaurar integralmente os contatos pertencentes àquele usuário.

## 6. Aba "Meu Perfil" e Otimização de Imagens (Avatares)
- **Navegação Principal:** Adicionar uma aba/seção **"Meu Perfil"** na interface principal (barra inferior no mobile / menu lateral no desktop).
- **Edição de Perfil:** Permitir ao usuário visualizar e atualizar seus dados cadastrais (nome, telefone com DDI/máscara, senha e foto de perfil).
- **Foto de Perfil nos Contatos (Com Compressão):**
  - Permitir upload de imagem ao criar ou editar um contato.
  - **Otimização Obrigatória:** Redimensionar e comprimir a imagem no cliente (via HTML5 `<canvas>` antes do envio) para no máximo `256x256px` em formato **WebP** ou **JPEG** (`qualidade 0.75`, limite aproximado de `50 KB`), evitando sobrecarga no banco e lentidão na listagem.
  - Exibir avatar com iniciais do nome quando o contato não possuir foto.

## 7. Personalização Visual e Papéis de Parede
- **Temas e Fundo da Agenda:** Adicionar nas configurações/perfil a opção de personalizar o visual da agenda:
  - Seletor de **Papéis de Parede predefinidos** (gradientes suaves, padrões minimalistas ou cores sólidas) + opção de upload de **imagem de fundo personalizada** (comprimida via canvas para no máximo `1280px` e `~150 KB`, com camada de contraste legível sobre o fundo para manter a leitura clara dos cards de contatos).
  - Persistência da escolha de tema/papel de parede vinculada ao perfil do usuário no banco de dados.

## 8. Entrega Real de E-mail Transacional (Localhost e Produção Pública)
- **Requisito de Negócio:** Qualquer usuário que acessar a aplicação publicada deve conseguir cadastrar seu próprio e-mail e receber o link de verificação diretamente em sua caixa de entrada real, sem depender de configurações locais do cliente.
- **Produção no Railway:** Enviar links pela API transacional do Brevo via HTTPS. Configurar no servidor `EMAIL_TRANSPORTE=brevo`, `BREVO_API_KEY`, `BREVO_FROM` com remetente verificado e `APP_BASE_URL` com a origem pública HTTPS.
- **Desenvolvimento e testes locais:** Usar MailKit via SMTP com Mailpit no Docker Compose. Para um SMTP real em ambiente compatível, configurar `EMAIL_TRANSPORTE=smtp`, `SMTP_HOST`, `SMTP_PORT`, `SMTP_USER`, `SMTP_PASS`, `SMTP_FROM`, `SMTP_SECURITY` e `APP_BASE_URL`.

## 9. Máscara na Exibição de Contatos

- Aplicar um formatador compartilhado de telefone na lista, nos detalhes quando disponíveis e na edição dos contatos existentes.
- Mostrar o DDI e a máscara do país na leitura, como `+55 (19) 99999-9999`. Preservar os dígitos armazenados e o número canônico usado no link de chamada.

## 10. Critérios de Aceitação
- [ ] Título "Agenda telefônica" aplicado em toda a aplicação.
- [ ] Layout validado em `375px` sem rolagem horizontal.
- [ ] Envio real do link de registro pela API HTTPS do Brevo no Railway, validado em uma caixa externa. Envio SMTP com MailKit e Mailpit validado no Docker Compose.
- [ ] Validação do link/token liberando o preenchimento completo do cadastro.
- [ ] Seletor de DDI permitindo digitar o código ou rolar a lista, com máscara aplicada tanto no input quanto nos contatos já cadastrados.
- [ ] Logout seguido de novo login carregando todos os contatos e preferências salvos daquela conta.
- [ ] Aba "Meu Perfil" funcional e upload de avatar/wallpaper comprimidos sem degradar a performance.

## 11. Ajuda de suporte N2 e cadastro assistido

- Na agenda autenticada, permitir a consulta à base Markdown por sintomas ou código de erro. Exibir os trechos usados como fontes e orientar a reformulação quando faltarem evidências.
- Usar um cliente HTTP em .NET para sintetizar respostas pela Groq quando configurada. Validar os identificadores de fonte no backend e preservar a busca local quando a síntese estiver indisponível.
- Em **Novo contato**, permitir extrair nome, e-mail e telefone de uma frase na API .NET e preencher o formulário para revisão. A persistência depende do botão **Salvar contato** e passa pelo CRUD existente.
