using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using Microsoft.Extensions.Options;

namespace Agenda.Api.Autenticacao;

public sealed class ConfiguracaoDeEmail
{
    public string? Servidor { get; set; }
    public int Porta { get; set; } = 25;
    public bool UsarTls { get; set; } = true;
    public SecureSocketOptions? Seguranca { get; set; }
    public string Remetente { get; set; } = "agenda@example.com";
    public string? Usuario { get; set; }
    public string? Senha { get; set; }
    public string OrigemPublica { get; set; } = "http://localhost:8080";

    public static void AplicarAmbiente(ConfiguracaoDeEmail legado, IConfiguration configuracao,
        ConfiguracaoDeEmail destino)
    {
        destino.Servidor = configuracao["SMTP_HOST"] ?? legado.Servidor;
        destino.Porta = configuracao.GetValue<int?>("SMTP_PORT") ?? legado.Porta;
        destino.Usuario = configuracao["SMTP_USER"] ?? legado.Usuario;
        destino.Senha = configuracao["SMTP_PASS"] ?? legado.Senha;
        destino.Remetente = configuracao["SMTP_FROM"] ?? legado.Remetente;
        destino.OrigemPublica = configuracao["APP_BASE_URL"] ?? legado.OrigemPublica;
        destino.Seguranca = configuracao.GetValue<SecureSocketOptions?>("SMTP_SECURITY") ??
            (legado.UsarTls ? SecureSocketOptions.StartTls : SecureSocketOptions.None);
    }
}

public interface IEnviadorDeEmail
{
    Task EnviarVerificacaoAsync(string destinatario, string token, CancellationToken cancelamento);
}

public sealed class FalhaNoEnvioDeEmail : Exception;

public sealed class EnviadorSmtp(IOptions<ConfiguracaoDeEmail> configuracao) : IEnviadorDeEmail
{
    public async Task EnviarVerificacaoAsync(string destinatario, string token, CancellationToken cancelamento)
    {
        var opcoes = configuracao.Value;
        if (string.IsNullOrWhiteSpace(opcoes.Servidor)) throw new FalhaNoEnvioDeEmail();

        var link = $"{opcoes.OrigemPublica.TrimEnd('/')}/?cadastro=verificar#token={Uri.EscapeDataString(token)}";
        using var mensagem = new MimeMessage
        {
            Subject = "Verifique seu e-mail na Agenda telefônica",
            Body = new TextPart("plain") { Text = $"Abra este link para concluir seu cadastro:\n\n{link}\n\nO link vale por 30 minutos. Você também pode colar este código:\n{token}" }
        };
        mensagem.From.Add(MailboxAddress.Parse(opcoes.Remetente));
        mensagem.To.Add(new MailboxAddress("", destinatario));
        using var cliente = new SmtpClient();

        using var prazo = CancellationTokenSource.CreateLinkedTokenSource(cancelamento);
        prazo.CancelAfter(TimeSpan.FromSeconds(12));
        try
        {
            await cliente.ConnectAsync(opcoes.Servidor, opcoes.Porta, opcoes.Seguranca ??
                SecureSocketOptions.StartTls, prazo.Token);
            if (!string.IsNullOrWhiteSpace(opcoes.Usuario))
                await cliente.AuthenticateAsync(opcoes.Usuario, opcoes.Senha ?? "", prazo.Token);
            await cliente.SendAsync(new MailKit.SendRequest(mensagem), prazo.Token);
        }
        catch (Exception erro) when (erro is SmtpCommandException or SmtpProtocolException or IOException
            or System.Net.Sockets.SocketException or MailKit.Security.AuthenticationException or SslHandshakeException ||
            erro is OperationCanceledException && !cancelamento.IsCancellationRequested)
        {
            throw new FalhaNoEnvioDeEmail();
        }
    }
}
