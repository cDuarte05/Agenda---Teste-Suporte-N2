# UX & Design System · Agenda telefônica

## 1. Leveza e Performance

Uma agenda telefônica precisa abrir instantaneamente em qualquer aparelho. Para atingir esse objetivo:

1. **PrimeVue 4 com Tree-Shaking e Tema Aura Customizado:** Uso exclusivo de imports por componente (`primevue/button`, `primevue/inputtext`, `primevue/select`, `primevue/dialog`, `primevue/popover`, `primevue/message`, `primevue/textarea`) e CSS modular enxuto (`14.65 kB` CSS bruto / `3.98 kB` gzip na base).
2. **Code Splitting por `defineAsyncComponent`:** Fluxos secundários só são baixados quando o usuário os abre:
   - `ModalExclusaoContato`: `1.09 kB` (`0.59 kB` gzip)
   - `SeletorDeImagem`: `2.06 kB` (`1.11 kB` gzip)
   - `FormularioDeContato`: `3.76 kB` (`1.77 kB` gzip)
   - `RecuperarSenha`: `4.27 kB` (`1.65 kB` gzip)
   - `MeuPerfil`: `6.25 kB` (`2.43 kB` gzip)
   - `ChatAjudaPainel`: `13.79 kB` (`5.25 kB` gzip) + `3.61 kB` CSS (`1.05 kB` gzip)
3. **Filtro instantâneo sem engasgos:** `BarraDeBuscaContatos.vue` usa debounce de `250ms` (`useDebounce`) para evitar rajadas de requisições durante a digitação.
4. **Animações leves:** Apenas `transform` e `opacity`, respeitando `@media (prefers-reduced-motion: reduce)`.

---

## 2. Estratégia Mobile-First (`360px` → Desktop)

- **Base móvel (`360px`–`430px`):**
  - Navegação inferior fixa (`NavegacaoPrincipal.vue`) com `safe-area-inset-bottom` para uso confortável com uma mão.
  - Alvos interativos com altura mínima de `44px` (`button`, `input`, `select`, links de e-mail/telefone na lista).
  - Prevenção rigorosa de rolagem horizontal (`overflow-x: clip`, `min-width: 0`, `overflow-wrap: anywhere`).
  - Inputs telefônicos com `type="tel"`, `inputmode="tel"` e `font-variant-numeric: tabular-nums`.
- **Escala progressiva:**
  - `>= 641px`: linha de contato reorganiza avatar, identificação, telefone e ações em 4 colunas; `SeletorDdi` alterna de Bottom Sheet para Popover ancorado ao gatilho.
  - `>= 900px`: navegação migra para menu lateral fixo (`12.5rem`) ao lado da lista.

---

## 3. Coerência Total no Tema Escuro e Papéis de Parede

- **Tema Escuro Sem Exceções (`tokens.css` + `base.css`):**
  - `useTema` alterna `.tema-escuro` e `document.documentElement.style.colorScheme = 'dark' | 'light'`, acionando também o `darkModeSelector: '.tema-escuro'` do PrimeVue.
  - Todos os componentes PrimeVue (`.p-select`, `.p-select-overlay`, `.p-dialog`, `.p-popover`, `.p-inputtext`, `.p-textarea`) e controles nativos (`<input>`, `<textarea>`, `<select>`, `<option>`, `<optgroup>`, `::placeholder`, `::file-selector-button`) recebem tokens `--p-*` e variáveis semânticas escuras, evitando caixas de seleção ou overlays com fundo branco estourado.
  - Barras de rolagem usam `scrollbar-color` e `::-webkit-scrollbar` alinhados aos tokens do tema ativo.
- **Papéis de Parede com Camada de Contraste (`wallpapers.css`):**
  - Os fundos `padrao`, `aurora`, `areia`, `trama` e `personalizado` recebem scrim calibrado claro/escuro e painéis translúcidos (`--bg-surface-glass` + `backdrop-filter: blur(8px)`), garantindo leitura nítida dos contatos sobre qualquer imagem.

---

## 4. Compressão Obrigatória via `<canvas>`

Antes de qualquer envio multipart para a API, `utils/imagens.ts` redimensiona e comprime no navegador em WebP (com fallback JPEG), reduzindo qualidade/escala progressivamente até respeitar os limites:

| Finalidade | Dimensão máxima | Limite em bytes |
|---|---|---|
| Avatar de perfil e contato | `256 × 256 px` | `50 KB` |
| Papel de parede personalizado | `1280 px` (maior lado) | `150 KB` |

---

## 5. Seletor de DDI, Máscara e Chat Flutuante

- **Seletor de DDI + Máscara:** Permite digitar código (`55`, `+55`, `351`) ou nome sem acento, mantém DDI compartilhado (`+1`) aberto para escolha explícita, aplica máscara em tempo real (`(99) 99999-9999` / `(99) 9999-9999`) e exibe contatos salvos com DDI e máscara (`+55 (19) 99999-9999`).
- **Chat Flutuante (Estilo Bolha IFConnect):**
  - Bolha discreta no canto inferior direito (`ChatAjudaFlutuante.vue`) com painel conversacional em balões (`ChatAjudaMensagens.vue`), sugestões rápidas por contexto (`ChatAjudaSugestoes.vue`) e botões de ação assistida (abrir Novo contato, ir para Meu Perfil, alternar tema ou recuperar senha).
  - Entrada livre sem bloqueios falsos de texto: caso o usuário digite e-mail ou telefone em sua dúvida, o widget higieniza o termo antes da busca na API mantendo sua mensagem original na conversa.
