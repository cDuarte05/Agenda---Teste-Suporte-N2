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
