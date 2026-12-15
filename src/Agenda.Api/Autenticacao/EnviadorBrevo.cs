using System.Net.Http.Json;
using Microsoft.Extensions.Options;

namespace Agenda.Api.Autenticacao;

public sealed class EnviadorBrevo(HttpClient cliente, IOptions<ConfiguracaoDeEmail> configuracao,
    ILogger<EnviadorBrevo> logger) : IEnviadorDeEmail
{
    public async Task EnviarVerificacaoAsync(string destinatario, string token, CancellationToken cancelamento)
    {
        var opcoes = configuracao.Value;
        using var pedido = new HttpRequestMessage(HttpMethod.Post, "https://api.brevo.com/v3/smtp/email")
        {
            Content = JsonContent.Create(new
            {
                sender = new { name = "Agenda telefônica", email = MimeKit.MailboxAddress.Parse(opcoes.Remetente).Address },
                to = new[] { new { email = destinatario } },
                subject = MensagemDeVerificacao.Assunto,
                textContent = MensagemDeVerificacao.CriarTexto(opcoes.OrigemPublica, token)
            })
        };
        pedido.Headers.Add("api-key", opcoes.ChaveBrevo);

        try
        {
            using var resposta = await cliente.SendAsync(pedido, HttpCompletionOption.ResponseHeadersRead, cancelamento);
            if (resposta.IsSuccessStatusCode) return;
            logger.LogWarning("Brevo recusou o envio de verificação com HTTP {Status}", (int)resposta.StatusCode);
        }
        catch (Exception erro) when (erro is HttpRequestException ||
            erro is OperationCanceledException && !cancelamento.IsCancellationRequested)
        {
            logger.LogWarning("Falha de conexão ou tempo limite no envio de verificação pelo Brevo");
        }

        throw new FalhaNoEnvioDeEmail();
    }
}
