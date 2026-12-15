# Agenda telefônica

[Abrir a agenda publicada](https://agenda-teste-suporte-n2-production.up.railway.app/) · [Publicação com Railway, Supabase e Brevo](docs/publicacao.md)

Agenda telefônica com **ASP.NET Core (.NET 10)** e **Vue 3 + TypeScript + PrimeVue 4 (`@primeuix/themes` Aura)**, com layout mobile-first e temas claro e escuro. Cada usuário gerencia seus contatos com DDI e máscara automática, personaliza foto e papel de parede com compressão no navegador, conta com recuperação de senha por e-mail e utiliza um widget flutuante de ajuda contextual.

---

## Destaques da Arquitetura e UI/UX

- **PrimeVue 4 + Leveza no Front-end:** Componentes PrimeVue 4 (`Button`, `InputText`, `Select`, `Dialog`, `Popover`, `Textarea`, `Message`) com tema Aura customizado (`definePreset`), imports individuais (tree-shaking), CSS modular (`tokens.css`, `base.css`, `wallpapers.css`), busca com debounce (`250ms`) e carregamento sob demanda (`defineAsyncComponent`) para modais, perfil, recuperação de senha e chat.
- **Mobile-First → Desktop:** Projetada para `360px`–`430px` (alvos mínimos de `44px`, zero scroll horizontal, `inputMode="tel"`, navegação inferior com `safe-area-inset-bottom`) com escala progressiva para tablet e desktop.
- **Tema escuro:** `color-scheme: dark` e estilização completa de `<input>`, `<textarea>`, `<select>`, `<option>`, modais, bottom sheets e barras de rolagem (`scrollbar-color`), além de camada de contraste (`backdrop-filter`) sobre papéis de parede.
- **Telefone com DDI e Máscara:** Seletor interativo por digitação de código/país ou rolagem (Bottom Sheet no mobile / Popover no desktop), máscara na digitação e na listagem (`+55 (19) 99999-9999`).
- **Compressão Obrigatória via `<canvas>`:** Avatares otimizados no cliente para até `256×256 px` (`<= 50 KB`) e papéis de parede para até `1280 px` (`<= 150 KB`) em WebP/JPEG.
- **Widget de Chat Flutuante de Ajuda:** Bolha conversacional componentizada em Vue (`ChatAjudaFlutuante`, `ChatAjudaCabecalho`, `ChatAjudaMensagens`, `ChatAjudaSugestoes`, `ChatAjudaEntrada`) com sugestões contextuais e ações assistidas dentro da agenda.
- **Recuperação de Senha ("Esqueci minha senha"):** Token de uso único com 15 minutos e confirmação validada no backend.

---

## Executar Localmente

### 1. Via Docker Compose (agenda, Worker, RabbitMQ e Mailpit)

```cmd
docker compose up --build
```

- Agenda local: `http://localhost:8080`
- Caixa SMTP local (Mailpit): `http://localhost:8025`
- Contas de demonstração: `analista@example.com` ou `revisor@example.com` (senha `Agenda-N2!2026`)

### 2. Em desenvolvimento (.NET + Vite)

Em um terminal (API na porta `8080`):

```cmd
dotnet run --project src/Agenda.Api --no-launch-profile -- --Demonstracao=true --urls=http://localhost:8080
```

Em outro terminal (Front-end Vue na porta `5173` com proxy `/api` → `8080`):

```cmd
cd src\agenda-web
npm ci
npm run dev
```

Swagger UI disponível em `http://localhost:8080/swagger` no modo demonstração/desenvolvimento. Use `POST /api/sessao/bearer` para obter o JWT e o botão **Authorize** para testar as rotas privadas. O [guia operacional](docs/publicacao.md#operação-do-jwt-e-da-fila) descreve renovação, diagnóstico e publicação.

---

## Roteiro N2 na branch de revisão

1. Suba o Compose, entre com a conta fictícia e abra **Ajuda**. Consulte `EMAIL_JA_CADASTRADO`, abra a fonte KB-001 e compare com o [procedimento de triagem](docs/suporte/kb-001-email-duplicado.md).
2. No mesmo chat, escreva `Adicione Henrique com número (11) 98765-4321 e e-mail henrique@example.com`. Confira os campos e clique em **Salvar contato**.
3. No chat, escreva `Busque Henrique` e confirme se o registro aparece na lista. O Compose funciona sem a chave Groq.

A frase com dados de contato passa pelo endpoint autenticado de rascunhos da própria agenda. A consulta de suporte envia à Groq apenas termos da base e trechos recuperados, quando a síntese está configurada.

## Testar recuperação e mensageria

1. Na tela de acesso, clique em **Esqueci minha senha**, informe `revisor@example.com` e envie.
2. Abra o link do Mailpit, defina e confirme a nova senha e entre novamente.
3. Abra o mesmo link outra vez e confirme a rejeição. Para diagnosticar entrega, consulte `docker compose logs worker rabbitmq`.

O Compose padrão usa SQLite. Para repetir com PostgreSQL, execute `docker compose -f docker-compose.yml -f compose.postgres.yaml up --build`. As consultas do CRUD, do perfil e das mídias usam Dapper. As escritas usam EF Core, com FluentValidation nos contratos e AutoMapper para projetar contatos.

## Testes e Build

### Backend (.NET / xUnit)

```cmd
dotnet test Agenda.slnx
```

### Frontend (Vitest + Vue Test Utils + TypeScript/Vite)

```cmd
cd src\agenda-web
npm test
npm run build
```

---

## Documentação

- [RAG de suporte, testes sem chaves e diagnóstico dos provedores](docs/suporte/rag.md)

- [Arquitetura e Árvore de Componentes](docs/ARCHITECTURE.md)
- [Decisões de UI/UX e Design System](docs/UX-DESIGN.md)
- [Especificação (spec.md)](spec.md), [Plano (plan.md)](plan.md) e [Tarefas (tasks.md)](tasks.md)
- [Arquitetura da API e ADRs](docs/arquitetura.md) · [Matriz de Aceite](docs/aceite.md)
- [Procedimento N2 para e-mail duplicado](docs/suporte/kb-001-email-duplicado.md)
