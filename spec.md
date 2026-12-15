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
- Em **Novo contato**, extrair nome, e-mail e telefone de uma frase na API .NET para revisão antes de salvar.

---

## 12. Refatoração Estrutural de Front-end (Vue) & UI/UX (Preservando o Backend)

- **Preservação Integral do Backend:** Manter intactos todos os controllers, serviços, banco de dados, migrations e contratos de API existentes (`9a14d2f`), adicionando apenas um controller pontual e autocontido para o fluxo de **"Esqueci a senha"**.
- **Leveza e Performance Máxima:**
  - Utilizar **PrimeVue 4 (`primevue`)** + **`@primeuix/themes` (Aura)** com imports individuais por componente (tree-shaking), tema customizado (`definePreset`) e CSS modular leve com transições apenas em `transform` e `opacity`.
  - Compressão obrigatória no cliente (`<canvas>`): avatares até `256x256px` (`<= 50 KB`) e papéis de parede até `1280px` (`<= 150 KB`).
  - Busca instantânea com debounce (`250ms`), paginação e `defineAsyncComponent` (lazy loading) para modais, perfil e chat.
- **Coerência Total no Tema Escuro:**
  - `color-scheme: dark` no tema escuro e estilização completa de `<input>`, `<textarea>`, `<select>`, `<option>`, `<optgroup>`, dropdowns, bottom sheets, modais, placeholders, bordas, foco e barras de rolagem (`scrollbar-color`).
  - Camada sutil de contraste (`backdrop-filter: blur(8px)` + overlay calibrado) sobre todos os papéis de parede.
- **Fluxo "Esqueci a senha":** Telas de solicitação por e-mail, validação de link/código (`/?recuperar=redefinir#token=...`) e redefinição de senha conectadas à API.
- **Widget de Chat Flutuante de Ajuda (Estilo IFConnect):**
  - Bolha flutuante discreta e acessível abrindo painel modular em Vue (`ChatAjudaFlutuante`, `ChatAjudaCabecalho`, `ChatAjudaMensagens`, `ChatAjudaSugestoes`, `ChatAjudaEntrada`).
  - Remoção completa da mensagem bloqueante antiga (`"Descreva o problema sem endereços, telefones ou credenciais."`) e do exemplo sem contexto (`"Ex. Meu link de cadastro expirou"`), oferecendo sugestões rápidas reais da agenda e fluxo assistido.

## 13. Critérios de Aceitação da Refatoração Front-end

- [x] Backend original e 35 testes existentes preservados integralmente (adição apenas do endpoint pontual `RecuperacaoDeSenhaController.cs`).
- [x] Frontend com **PrimeVue 4 + Aura customizado**, tree-shaking por componente (`173.41 kB` gzip principal + chunks lazy), Mobile-First (`360px`–`430px`, alvos `>= 44px`, zero scroll horizontal, `inputMode="tel"`), busca com debounce (`250ms`) e lazy loading (`defineAsyncComponent`).
- [x] Coerência absoluta no tema escuro em todos os controles (`<select>`, `<option>`, `<input>`, `<textarea>`, modais, bottom sheets, scrollbars) e camada de contraste legível (`backdrop-filter: blur(8px)`) sobre papéis de parede.
- [x] Seletor de DDI (digitação e rolagem) + máscara em tempo real e na listagem de contatos (`+55 (19) 99999-9999`).
- [x] Aba "Meu Perfil" e compressão `<canvas>` (`<= 256px / 50 KB` e `<= 1280px / 150 KB`) funcionais.
- [x] Fluxo completo de "Esqueci a senha" (`RecuperarSenha.vue`) e widget de chat flutuante componentizado em Vue sem mensagens bloqueantes antigas.
- [x] Testes automatizados de frontend (20 testes Vitest aprovados) cobrindo máscara/DDI, contatos, tema, recuperação e chat, além de documentação completa (`README.md`, `docs/ARCHITECTURE.md`, `docs/UX-DESIGN.md`).
