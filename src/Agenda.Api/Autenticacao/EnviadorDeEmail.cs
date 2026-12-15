using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace Agenda.Api.Autenticacao;

public sealed class ConfiguracaoDeEmail
{
    public string? Servidor { get; init; }
    public int Porta { get; init; } = 25;
    public bool UsarTls { get; init; } = true;
    public string Remetente { get; init; } = "agenda@example.com";
    public string? Usuario { get; init; }
    public string? Senha { get; init; }
    public string OrigemPublica { get; init; } = "http://localhost:8080";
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
        using var mensagem = new MailMessage(opcoes.Remetente, destinatario,
            "Verifique seu e-mail na Agenda telefônica",
            $"Abra este link para concluir seu cadastro:\n\n{link}\n\nO link vale por 30 minutos. Você também pode colar este código:\n{token}");
        using var cliente = new SmtpClient(opcoes.Servidor, opcoes.Porta) { EnableSsl = opcoes.UsarTls };
        if (!string.IsNullOrEmpty(opcoes.Usuario))
            cliente.Credentials = new NetworkCredential(opcoes.Usuario, opcoes.Senha);

        using var prazo = CancellationTokenSource.CreateLinkedTokenSource(cancelamento);
        prazo.CancelAfter(TimeSpan.FromSeconds(12));
        try
        {
            await cliente.SendMailAsync(mensagem, prazo.Token);
        }
        catch (Exception erro) when (erro is SmtpException || erro is OperationCanceledException && !cancelamento.IsCancellationRequested)
        {
            throw new FalhaNoEnvioDeEmail();
        }
    }
}
