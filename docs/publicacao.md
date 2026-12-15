# Publicar a Agenda telefônica

A [agenda publicada](https://agenda-teste-suporte-n2-production.up.railway.app/) roda no Railway. O Dockerfile da raiz empacota ASP.NET Core e Vue no mesmo serviço. O EF Core aplica as migrations no esquema `agenda` do PostgreSQL no Supabase. A autenticação usa ASP.NET Core Identity. Mantenha o esquema `agenda` fora da lista de esquemas expostos pela Data API.

## Decisões de hospedagem

A entrega precisava de uma URL pública para avaliação, execução local sem serviços externos e baixo custo de operação. Separei a publicação da demonstração local para atender aos dois modos de avaliação.

| Decisão | Motivo e implicação |
| --- | --- |
| Railway para ASP.NET Core e Vue | O Railway executa a imagem do projeto. A API serve o Vue na mesma origem, com uma URL pública e um único serviço para publicar e diagnosticar. |
| PostgreSQL gerenciado no Supabase | O banco fica fora do contêiner da API e preserva os dados entre publicações. Isso permite usar PostgreSQL online e manter SQLite como padrão simples para o Compose. |
| Brevo por HTTPS | Cadastro e recuperação precisam entregar links a caixas reais. A API transacional por HTTPS evita depender da saída SMTP na hospedagem. |
| RabbitMQ, Worker e Mailpit no Compose | O recrutador pode avaliar fila, retentativas e e-mail em isolamento, sem chaves de provedores. A publicação usa envio direto pelo Brevo e não oferece as retentativas do Worker do Compose. |

Na demonstração pública, o Railway é o ponto de partida para investigar falhas da API, e o Brevo indica o estado da entrega. O endpoint `/health/ready` verifica a conectividade com o banco. [Operação após o Trial](#manutenção-da-demonstração-online) · [Logs e diagnóstico N2](../README.md#logs-e-diagnóstico-n2)

## Railway e Supabase

1. No Supabase, abra **Connect** e obtenha os dados do pooler em modo **Session**, porta 5432. O contêiner inclui a CA pública do Supabase para validar a cadeia TLS e o nome do servidor.
2. Conecte o repositório GitHub ao serviço no Railway. Em **Networking**, gere o domínio HTTPS e aponte para a porta `8080`.
3. Em **Variables**, configure os valores abaixo e publique. Guarde a conexão com senha e a chave do Brevo como segredos do serviço.

| Variável | Valor |
|---|---|
| `ASPNETCORE_HTTP_PORTS` | `8080` |
| `Banco__Provedor` | `Postgres` |
| `ConnectionStrings__Agenda` | `Host=<pooler>;Port=5432;Database=postgres;Username=<usuário do pooler>;Password=<senha>;SSL Mode=VerifyFull` |
| `Demonstracao` | `false` |
| `APP_BASE_URL` | Origem pública HTTPS, como `https://agenda-teste-suporte-n2-production.up.railway.app` |
| `EMAIL_TRANSPORTE` | `brevo` |
| `BREVO_API_KEY` | Chave com permissão de envio transacional |
| `BREVO_FROM` | Remetente verificado no Brevo |

## E-mail pelo Brevo

1. Em **Remetentes, domínio, IPs**, adicione o remetente e confirme a verificação enviada a ele. Confira se a conta pode enviar e-mails transacionais.
2. Gere uma chave para a integração transacional e configure-a no Railway. O Brevo pode reescrever o remetente visível com um endereço do próprio serviço.
3. Na publicação atual, em **Segurança → IPs autorizados**, o bloqueio para **chaves API** foi desativado com autorização do responsável. Isso permite o envio quando o IP de saída do Railway mudar. Com essa configuração, qualquer IP pode fazer chamadas com uma chave válida. [Controle de IPs no Brevo](https://help.brevo.com/hc/en-us/articles/5740111683858-Authorize-and-block-IP-addresses-for-API-and-SMTP-security)

A produção usa a API HTTPS do Brevo porque o Railway desabilita a saída SMTP nos planos Free, Trial e Hobby. O Compose padrão usa MailKit e Mailpit. Para usar um provedor SMTP real em um ambiente com saída SMTP, configure `EMAIL_TRANSPORTE=smtp` e as variáveis `SMTP_*` de `.env.example`. Use `StartTls` na porta 587 ou `SslOnConnect` na 465 conforme o provedor. [Rede de saída no Railway](https://docs.railway.com/networking/outbound-networking)

## Validar a publicação

1. Verifique `/health/ready` e abra a agenda em uma janela sem sessão.
2. Solicite cadastro com um endereço ainda sem conta. Confirme a entrega na caixa de entrada ou no spam, abra o link e confira **E-mail verificado**. O link vale por 30 minutos e só pode ser usado uma vez.
3. Conclua o cadastro, faça login, crie um contato e confira se ele reaparece após sair e entrar de novo.
4. Se o e-mail falhar, consulte os logs do Railway e os logs transacionais do Brevo. Em caso de erro de autorização, verifique a chave, a permissão de envio e a política de IP. Se o link apontar para o destino incorreto, confira `APP_BASE_URL`. A resposta HTTP 202 confirma a aceitação da solicitação. A entrega deve ser confirmada na caixa de destino.

As migrations PostgreSQL provisionam um banco novo. Para transferir dados de SQLite, prepare uma migração com backup e preserve os vínculos de cada usuário. Para testar PostgreSQL localmente, execute `docker compose -f docker-compose.yml -f compose.postgres.yaml up --build`.

## Manutenção da demonstração online

- Ao encerrar o Trial, confira os planos disponíveis em **Plans**, escolha **Free** se estiver disponível e acompanhe o consumo em **Usage**. Se o serviço estiver inativo após a mudança, verifique o estado do deploy antes de republicar a branch `master`. [Plano Free do Railway](https://docs.railway.com/pricing/free-plan)
- Se o Supabase indicar que o projeto está pausado, restaure-o no painel. Em seguida, repita o [roteiro de validação da publicação](#validar-a-publicação) para conferir a disponibilidade, o login e a entrega de e-mail. [Pausa e restauração no Supabase](https://supabase.com/docs/guides/platform/free-project-pausing)

## Operação do JWT e da fila

A interface usa JWT em cookie HttpOnly e antiforgery na escrita. O JWT dura 30 minutos. Clientes Bearer usam a mesma validação de assinatura, emissor, audiência, prazo e sessão. O logout revoga o identificador da sessão no banco. A troca ou a redefinição de senha invalida tokens emitidos com o carimbo anterior do Identity.

No Swagger local, obtenha o token com `POST /api/sessao/bearer` e informe o valor de `access_token` no botão **Authorize**. Clientes de API chamam `GET /api/sessao/token` e enviam o cookie e `X-CSRF-TOKEN` ao solicitar o primeiro token. Com Bearer válido, use `POST /api/sessao/renovar` antes do vencimento e substitua o token pelo retornado. O token anterior é revogado.

| Sintoma | Verificação N2 |
|---|---|
| Link de recuperação inválido | Compare o horário da solicitação com o prazo de 15 minutos. Confira se já foi usado. Solicite um novo link para reproduzir, sem copiar o token. |
| A API respondeu 202, mas o e-mail não chegou | Veja `docker compose logs worker rabbitmq`. Na publicação, confira o estado do provedor transacional. O 202 confirma a aceitação da solicitação, e a caixa de destino confirma a entrega. |
| Envio falhou repetidamente | O Worker tenta novamente com atraso. Na quarta falha encaminha a mensagem para `agenda.email.falhas`. Use o ID do evento para investigar e corrija broker, remetente ou provedor antes de solicitar um novo link. |
| Cliente recebeu 401 | Confira validade do JWT e política de revogação. Faça novo login após expiração, logout ou troca de senha. Registre horário, versão, rota e status sem reproduzir cabeçalhos de credenciais. |

Em produção, use uma `JWT_CHAVE` de alta entropia com pelo menos 32 bytes. A demonstração pode usar uma chave efêmera, que exige novo login após reiniciar a API. Para ativar a entrega assíncrona no Railway, disponibilize um broker durável e um Worker privado, com a mesma conexão PostgreSQL e chaves de Data Protection persistentes e compartilhadas com a API. Configure `FilaEmail__Ativa=true` na API e no Worker, `FilaEmail__Worker=true` no Worker, `FilaEmail__Uri` com a conexão AMQP/AMQPS e `FilaEmail__Chaves` com o caminho das chaves compartilhadas. Reserve um volume persistente adequado ou implemente armazenamento compartilhado de chaves se os serviços tiverem volumes isolados.

A outbox grava o evento junto à emissão do token. O RabbitMQ recebe apenas o ID. O conteúdo permanece cifrado no banco até a entrega, expiração ou falha definitiva. O Worker deduplica mensagens já processadas. Se o provedor aceitar o e-mail e o processo cair antes de confirmar no banco, um reenvio ainda é possível. O Compose local usa MailKit e Mailpit. A configuração publicada existente pode continuar com Brevo HTTPS direto até a infraestrutura de fila estar disponível.

O AutoMapper aceita `AUTOMAPPER_LICENCA`. Verifique a licença aplicável ao ambiente antes da implantação. [Licenciamento do AutoMapper](https://luckypennysoftware.com/faq)
