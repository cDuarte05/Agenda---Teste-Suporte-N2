using System.Net;
using System.Text.Json;
using Agenda.Api.Autenticacao;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Agenda.Testes;

public sealed class EnvioDeEmailResend
{
    [Fact]
    public async Task EnviarLinkPublicoComTokenNoFragmento()
    {
        using var cliente = new HttpClient(new TransporteDeTeste(async (pedido, cancelamento) =>
        {
            Assert.Equal(HttpMethod.Post, pedido.Method);
            Assert.Equal("https://api.resend.com/emails", pedido.RequestUri!.AbsoluteUri);
            Assert.Equal("Bearer teste-sem-permissao", pedido.Headers.Authorization!.ToString());
            using var corpo = JsonDocument.Parse(await pedido.Content!.ReadAsStringAsync(cancelamento));
            Assert.Equal("agenda@example.com", corpo.RootElement.GetProperty("from").GetString());
            Assert.Equal("contato@example.com", corpo.RootElement.GetProperty("to")[0].GetString());
            Assert.Contains("https://agenda.example.com/?cadastro=verificar#token=token%2B%2F",
                corpo.RootElement.GetProperty("text").GetString());
            return new HttpResponseMessage(HttpStatusCode.OK);
        }));
        await CriarEnviador(cliente).EnviarVerificacaoAsync("contato@example.com", "token+/", CancellationToken.None);
    }

    [Fact]
    public async Task TratarRecusaDoProvedorComoFalhaDeEnvio()
    {
        using var cliente = new HttpClient(new TransporteDeTeste((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.Forbidden))));
        await Assert.ThrowsAsync<FalhaNoEnvioDeEmail>(() => CriarEnviador(cliente)
            .EnviarVerificacaoAsync("contato@example.com", "token", CancellationToken.None));
    }

    private static EnviadorResend CriarEnviador(HttpClient cliente) => new(cliente, Options.Create(
        new ConfiguracaoDeEmail
        {
            ChaveResend = "teste-sem-permissao", OrigemPublica = "https://agenda.example.com",
            Remetente = "agenda@example.com"
        }), NullLogger<EnviadorResend>.Instance);

    private sealed class TransporteDeTeste(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage pedido, CancellationToken cancelamento) =>
            responder(pedido, cancelamento);
    }
}
