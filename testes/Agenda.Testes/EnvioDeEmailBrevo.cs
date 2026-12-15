using System.Net;
using System.Text.Json;
using Agenda.Api.Autenticacao;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Agenda.Testes;

public sealed class EnvioDeEmailBrevo
{
    [Theory]
    [InlineData(HttpStatusCode.Created)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task UsarEnderecoVerificadoETratarRespostaDoProvedor(HttpStatusCode status)
    {
        using var cliente = new HttpClient(new TransporteDeTeste(async (pedido, cancelamento) =>
        {
            Assert.Equal(HttpMethod.Post, pedido.Method);
            Assert.Equal("https://api.brevo.com/v3/smtp/email", pedido.RequestUri!.AbsoluteUri);
            Assert.Equal("chave-de-teste", Assert.Single(pedido.Headers.GetValues("api-key")));
            using var corpo = JsonDocument.Parse(await pedido.Content!.ReadAsStringAsync(cancelamento));
            Assert.Equal("remetente@example.com", corpo.RootElement.GetProperty("sender").GetProperty("email").GetString());
            Assert.Equal("visitante@example.net", corpo.RootElement.GetProperty("to")[0].GetProperty("email").GetString());
            Assert.Contains("https://agenda.example.com/?cadastro=verificar#token=token%2B",
                corpo.RootElement.GetProperty("textContent").GetString());
            return new HttpResponseMessage(status);
        }));
        var enviador = new EnviadorBrevo(cliente, Options.Create(new ConfiguracaoDeEmail
        {
            ChaveBrevo = "chave-de-teste", OrigemPublica = "https://agenda.example.com",
            Remetente = "remetente@example.com"
        }), NullLogger<EnviadorBrevo>.Instance);
        if (status == HttpStatusCode.Created)
            await enviador.EnviarVerificacaoAsync("visitante@example.net", "token+", CancellationToken.None);
        else
            await Assert.ThrowsAsync<FalhaNoEnvioDeEmail>(() =>
                enviador.EnviarVerificacaoAsync("visitante@example.net", "token+", CancellationToken.None));
    }

    private sealed class TransporteDeTeste(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage pedido, CancellationToken cancelamento) =>
            responder(pedido, cancelamento);
    }
}
