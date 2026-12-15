# Publicar a Agenda telefônica

A [agenda publicada](https://agenda-teste-suporte-n2-production.up.railway.app/) roda no Railway. O Dockerfile da raiz empacota ASP.NET Core e Vue no mesmo serviço. O EF Core aplica as migrations no esquema `agenda` do PostgreSQL no Supabase. A autenticação usa ASP.NET Core Identity. Mantenha o esquema `agenda` fora da lista de esquemas expostos pela Data API.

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

As migrations PostgreSQL provisionam um banco novo. Para transferir dados de SQLite, prepare uma migração com backup e preserve os vínculos de cada usuário. Para testar PostgreSQL localmente, execute `docker compose -f compose.yaml -f compose.postgres.yaml up --build`.
