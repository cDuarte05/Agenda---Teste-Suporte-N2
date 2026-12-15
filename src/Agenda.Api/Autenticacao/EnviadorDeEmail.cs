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
    public string Transporte { get; set; } = "smtp";
    public string? ChaveResend { get; set; }
    public string? ChaveBrevo { get; set; }

    public static void AplicarAmbiente(ConfiguracaoDeEmail legado, IConfiguration configuracao,
        ConfiguracaoDeEmail destino)
    {
        destino.Servidor = configuracao["SMTP_HOST"] ?? legado.Servidor;
        destino.Porta = configuracao.GetValue<int?>("SMTP_PORT") ?? legado.Porta;
        destino.Usuario = configuracao["SMTP_USER"] ?? legado.Usuario;
        destino.Senha = configuracao["SMTP_PASS"] ?? legado.Senha;
        destino.Transporte = configuracao["EMAIL_TRANSPORTE"] ?? legado.Transporte;
        destino.ChaveResend = configuracao["RESEND_API_KEY"];
        destino.ChaveBrevo = configuracao["BREVO_API_KEY"];
        destino.Remetente = destino.Transporte switch
        {
            "brevo" => configuracao["BREVO_FROM"] ?? legado.Remetente,
            "resend" => configuracao["RESEND_FROM"] ?? legado.Remetente,
            _ => configuracao["SMTP_FROM"] ?? legado.Remetente
        };
        destino.OrigemPublica = configuracao["APP_BASE_URL"] ?? legado.OrigemPublica;
        destino.Seguranca = configuracao.GetValue<SecureSocketOptions?>("SMTP_SECURITY") ??
            (legado.UsarTls ? SecureSocketOptions.StartTls : SecureSocketOptions.None);
    }
}

public interface IEnviadorDeEmail
{
    Task EnviarVerificacaoAsync(string destinatario, string token, CancellationToken cancelamento);
    Task EnviarRecuperacaoAsync(string destinatario, string token, CancellationToken cancelamento);
}

public sealed class FalhaNoEnvioDeEmail : Exception;

internal static class MensagemDeVerificacao
{
    public const string Assunto = "Verifique seu e-mail na Agenda telefônica";

    public static string CriarTextoDeRecuperacao(string origem, string token)
    {
        var link = $"{origem.TrimEnd('/')}/reset-password?token={Uri.EscapeDataString(token)}";
        return $"Abra este link para redefinir sua senha:\n\n{link}\n\nO link vale por 15 minutos.";
    }

    public static string CriarTexto(string origem, string token)
    {
        var link = $"{origem.TrimEnd('/')}/?cadastro=verificar#token={Uri.EscapeDataString(token)}";
        return $"Abra este link para concluir seu cadastro:\n\n{link}\n\nO link vale por 30 minutos. Você também pode colar este código:\n{token}";
    }
}

public sealed class EnviadorSmtp(IOptions<ConfiguracaoDeEmail> configuracao) : IEnviadorDeEmail
{
    public Task EnviarVerificacaoAsync(string destinatario, string token, CancellationToken cancelamento) =>
        Enviar(destinatario, MensagemDeVerificacao.Assunto,
            MensagemDeVerificacao.CriarTexto(configuracao.Value.OrigemPublica, token), cancelamento);

    public Task EnviarRecuperacaoAsync(string destinatario, string token, CancellationToken cancelamento) =>
        Enviar(destinatario, "Redefinir senha da Agenda telefônica",
            MensagemDeVerificacao.CriarTextoDeRecuperacao(configuracao.Value.OrigemPublica, token), cancelamento);

    private async Task Enviar(string destinatario, string assunto, string texto, CancellationToken cancelamento)
    {
        var opcoes = configuracao.Value;
        if (string.IsNullOrWhiteSpace(opcoes.Servidor)) throw new FalhaNoEnvioDeEmail();

        using var mensagem = new MimeMessage
        {
            Subject = assunto,
            Body = new TextPart("plain") { Text = texto }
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
