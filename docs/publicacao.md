# Publicar a Agenda telefônica

O contêiner serve Vue e ASP.NET Core no mesmo endereço. Em nuvem, o EF Core usa PostgreSQL e aplica as migrations do esquema `agenda`. A aplicação continua usando Identity para sessão e autorização. Manter o esquema `agenda` fora da lista de esquemas expostos pela Data API no Supabase. Apenas a aplicação deve receber a conexão de banco.

## Projeto Supabase e contêiner

Para usar o Brevo no Railway, valide o remetente em **Senders** e confirme que o envio transacional da conta está ativo. Configure `EMAIL_TRANSPORTE=brevo`, `BREVO_API_KEY` como segredo e `BREVO_FROM` com o endereço validado. Mantenha `APP_BASE_URL` apontando para a agenda pública. O Brevo pode substituir o endereço visível de um remetente gratuito por um endereço transacional do próprio serviço.

Nos planos Trial, Free e Hobby do Railway, configure `EMAIL_TRANSPORTE=resend`, `RESEND_API_KEY` como segredo e `RESEND_FROM` com um remetente de domínio verificado no Resend. Mantenha `APP_BASE_URL` apontando para a agenda pública. O remetente de teste `onboarding@resend.dev` permite confirmar o fluxo somente no endereço associado à conta Resend. Mailpit e SMTP continuam disponíveis no Compose local.

O contêiner inclui a [CA pública do Supabase](https://supabase-downloads.s3-ap-southeast-1.amazonaws.com/prod/ssl/prod-ca-2021.crt). Em conexões ao pooler com `SSL Mode=VerifyFull`, ela permite validar a cadeia TLS e o nome do servidor.

1. Escolher um projeto Supabase separado para a agenda. Na opção **Connect**, obter os parâmetros do pooler em modo **Session**, porta 5432, para acesso por IPv4. Configurar a conexão como segredo do servidor.
2. Conectar o repositório GitHub ao serviço Railway. O serviço usa o Dockerfile da raiz. Gerar o domínio HTTPS e direcioná-lo para a porta 8080.
3. Configurar as variáveis abaixo e publicar. Confirmar `/health/ready`, acesso à tela, cadastro por e-mail, CRUD e leitura dos dados após redeploy.

| Variável | Valor |
|---|---|
| `ASPNETCORE_HTTP_PORTS` | `8080` |
| `Banco__Provedor` | `Postgres` |
| `ConnectionStrings__Agenda` | `Host=<pooler>;Port=5432;Database=postgres;Username=<usuário do pooler>;Password=<segredo>;SSL Mode=VerifyFull` |
| `Demonstracao` | `false` |
| `APP_BASE_URL` | Origem pública HTTPS do contêiner |
| `SMTP_HOST`, `SMTP_PORT`, `SMTP_SECURITY`, `SMTP_USER`, `SMTP_PASS`, `SMTP_FROM` | Credenciais e remetente verificado do provedor transacional. Usar StartTls na porta 587 ou SslOnConnect na 465 conforme o provedor. |

O envio SMTP direto no Railway requer um plano com saída SMTP habilitada. Confirmar o plano antes de provisionar cobrança. A demonstração local segue usando Mailpit. É possível validar a aplicação completa com PostgreSQL local usando `docker compose -f compose.yaml -f compose.postgres.yaml up --build`.

As migrations PostgreSQL provisionam um banco novo. Para transferir usuários ou contatos da cópia em SQLite, confirmar o conjunto de dados autorizado, preparar uma migração de dados com backup e testar a preservação dos vínculos. Nunca publicar o arquivo local do banco.
