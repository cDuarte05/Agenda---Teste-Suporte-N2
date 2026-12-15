using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Agenda.Api.Autenticacao;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Agenda.Testes;

public sealed class FluxoDeCadastro
{
    [Fact]
    public async Task VerificaPorEmailUmaUnicaVezEEntraComContaConfirmada()
    {
        using var ambiente = new AmbienteDeCadastro();
        using var cliente = ambiente.CreateClient();
        Assert.Equal(HttpStatusCode.Accepted, (await Enviar(cliente, "solicitacoes", new { email = "nova@example.com" })).StatusCode);
        var token = Assert.Single(ambiente.Email.Tokens);
        var verificacao = await Enviar(cliente, "verificacoes", new { token });
        Assert.Equal(HttpStatusCode.OK, verificacao.StatusCode);
        Assert.Equal("nova@example.com", (await verificacao.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("email").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, (await Enviar(cliente, "verificacoes", new { token })).StatusCode);

        var dados = new { nome = "Nova Pessoa", senha = "Senha!1234", telefone = new { paisIso = "PT", numeroNacional = "912345678" } };
        using var semAutorizacao = ambiente.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await Enviar(semAutorizacao, "conclusoes", dados)).StatusCode);
        var resultados = await Task.WhenAll(Enviar(cliente, "conclusoes", dados), Enviar(cliente, "conclusoes", dados));
        Assert.Single(resultados, resposta => resposta.StatusCode == HttpStatusCode.Created);
        Assert.Single(resultados, resposta => resposta.StatusCode == HttpStatusCode.Unauthorized);
        Assert.Equal(HttpStatusCode.NoContent, (await Enviar(cliente, "../sessao/entrar",
            new { email = "nova@example.com", dados.senha })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/api/contatos")).StatusCode);
    }

    [Fact]
    public async Task ReenvioSubstituiTokenEPorFimLinkExpira()
    {
        using var ambiente = new AmbienteDeCadastro();
        using var cliente = ambiente.CreateClient();
        var pedido = new { email = "reenvio@example.com" };
        Assert.Equal(HttpStatusCode.Accepted, (await Enviar(cliente, "solicitacoes", pedido)).StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, (await Enviar(cliente, "solicitacoes", pedido)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Enviar(cliente, "verificacoes", new { token = ambiente.Email.Tokens[0] })).StatusCode);
        ambiente.Relogio.Agora = ambiente.Relogio.Agora.AddMinutes(31);
        Assert.Equal(HttpStatusCode.BadRequest, (await Enviar(cliente, "verificacoes", new { token = ambiente.Email.Tokens[1] })).StatusCode);
    }

    [Fact]
    public async Task EnvioIndisponivelEExcessoDeSolicitacoesTemRespostasProprias()
    {
        using var ambiente = new AmbienteDeCadastro();
        using var cliente = ambiente.CreateClient();
        ambiente.Email.Indisponivel = true;
        var pedido = new { email = "limite@example.com" };
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await Enviar(cliente, "solicitacoes", pedido)).StatusCode);
        ambiente.Email.Indisponivel = false;
        Assert.Equal(HttpStatusCode.Accepted, (await Enviar(cliente, "solicitacoes", pedido)).StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, (await Enviar(cliente, "solicitacoes", pedido)).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await Enviar(cliente, "solicitacoes", pedido)).StatusCode);
    }

    private static async Task<HttpResponseMessage> Enviar(HttpClient cliente, string rota, object dados)
    {
        var token = await cliente.GetFromJsonAsync<JsonElement>("/api/sessao/token");
        using var requisicao = new HttpRequestMessage(HttpMethod.Post, "/api/cadastro/" + rota)
        {
            Content = JsonContent.Create(dados)
        };
        requisicao.Headers.Add("X-CSRF-TOKEN", token.GetProperty("token").GetString());
        return await cliente.SendAsync(requisicao);
    }

    private sealed class AmbienteDeCadastro : WebApplicationFactory<Program>
    {
        private readonly string caminho = Path.Combine(Path.GetTempPath(), $"cadastro-{Guid.NewGuid():N}.db");
        internal CaixaDeTeste Email { get; } = new();
        internal RelogioDeTeste Relogio { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder construtor)
        {
            construtor.UseSetting("Demonstracao", "true");
            construtor.UseSetting("ConnectionStrings:Agenda", $"Data Source={caminho};Pooling=False");
            construtor.ConfigureServices(servicos =>
            {
                servicos.RemoveAll<IEnviadorDeEmail>();
                servicos.RemoveAll<TimeProvider>();
                servicos.AddSingleton<IEnviadorDeEmail>(Email);
                servicos.AddSingleton<TimeProvider>(Relogio);
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) File.Delete(caminho);
        }
    }

    private sealed class CaixaDeTeste : IEnviadorDeEmail
    {
        public List<string> Tokens { get; } = [];
        public bool Indisponivel { get; set; }

        public Task EnviarVerificacaoAsync(string destinatario, string token, CancellationToken cancelamento)
        {
            if (Indisponivel) throw new FalhaNoEnvioDeEmail();
            Tokens.Add(token);
            return Task.CompletedTask;
        }
    }

    private sealed class RelogioDeTeste : TimeProvider
    {
        public DateTimeOffset Agora { get; set; } = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => Agora;
    }
}
