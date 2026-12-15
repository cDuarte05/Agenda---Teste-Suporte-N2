using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Options;

namespace Agenda.Api.Autenticacao;

public sealed class EnviadorResend(HttpClient cliente, IOptions<ConfiguracaoDeEmail> configuracao,
    ILogger<EnviadorResend> logger) : IEnviadorDeEmail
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
        using var pedido = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails")
        {
            Content = JsonContent.Create(new
            {
                from = opcoes.Remetente,
                to = new[] { destinatario },
                subject = assunto,
                text = texto
            })
        };
        pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", opcoes.ChaveResend);

        try
        {
            using var resposta = await cliente.SendAsync(pedido, HttpCompletionOption.ResponseHeadersRead, cancelamento);
            if (resposta.IsSuccessStatusCode) return;
            logger.LogWarning("Resend recusou o envio de verificação com HTTP {Status}", (int)resposta.StatusCode);
        }
        catch (Exception erro) when (erro is HttpRequestException ||
            erro is OperationCanceledException && !cancelamento.IsCancellationRequested)
        {
            logger.LogWarning("Falha de conexão ou tempo limite no envio de verificação pelo Resend");
        }

        throw new FalhaNoEnvioDeEmail();
    }
}
