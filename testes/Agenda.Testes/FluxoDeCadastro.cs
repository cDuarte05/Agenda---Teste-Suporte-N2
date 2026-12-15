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
        var agenda = await cliente.GetFromJsonAsync<JsonElement>("/api/contatos");
        var itens = agenda.GetProperty("itens").EnumerateArray().ToArray();
        Assert.Equal(5, itens.Length);
        Assert.Contains(itens, item => item.GetProperty("nome").GetString() == "Diretoria de TI");
        Assert.All(itens, item => Assert.EndsWith("@example.com", item.GetProperty("email").GetString()));

        Assert.Equal(HttpStatusCode.NoContent, (await Enviar(semAutorizacao, "../sessao/entrar",
            new { email = "revisor@example.com", senha = "Agenda-N2!2026" })).StatusCode);
        var outraAgenda = await semAutorizacao.GetFromJsonAsync<JsonElement>("/api/contatos");
        Assert.Empty(outraAgenda.GetProperty("itens").EnumerateArray());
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

    [Fact]
    public async Task RecuperacaoExigeConfirmacaoExpiraERevogaJwt()
    {
        using var ambiente = new AmbienteDeCadastro();
        using var cliente = ambiente.CreateClient();
        await Enviar(cliente, "../sessao/entrar", new { email = "analista@example.com", senha = "Agenda-N2!2026" });
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/api/contatos")).StatusCode);
        using var navegador = ambiente.CreateClient();
        var conhecido = await Enviar(navegador, "../recuperacao-senha/solicitacoes", new { email = "analista@example.com" });
        var desconhecido = await Enviar(navegador, "../recuperacao-senha/solicitacoes", new { email = "ausente@example.com" });
        Assert.Equal(HttpStatusCode.Accepted, conhecido.StatusCode);
        Assert.Equal(await conhecido.Content.ReadAsStringAsync(), await desconhecido.Content.ReadAsStringAsync());
        var token = Assert.Single(ambiente.Email.Tokens);
        Assert.Equal(43, token.Length);
        Assert.Equal(HttpStatusCode.OK, (await Enviar(navegador, "../recuperacao-senha/validacoes", new { token })).StatusCode);
        const string senha = "Recuperada!2026";
        Assert.Equal(HttpStatusCode.BadRequest, (await Enviar(navegador, "../recuperacao-senha/redefinicoes",
            new { token, novaSenha = senha, confirmarSenha = "Divergente!" })).StatusCode);
        ambiente.Relogio.Agora = ambiente.Relogio.Agora.AddMinutes(15);
        Assert.Equal(HttpStatusCode.BadRequest, (await Enviar(navegador, "../recuperacao-senha/validacoes", new { token })).StatusCode);
        await Enviar(navegador, "../recuperacao-senha/solicitacoes", new { email = "analista@example.com" });
        var pedido = new { token = ambiente.Email.Tokens.Last(), novaSenha = senha, confirmarSenha = senha };
        Assert.Equal(HttpStatusCode.NoContent, (await Enviar(navegador, "../recuperacao-senha/redefinicoes", pedido)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Enviar(navegador, "../recuperacao-senha/redefinicoes", pedido)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/contatos")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Enviar(navegador, "../sessao/entrar",
            new { email = "analista@example.com", senha })).StatusCode);
    }

    [Fact]
    public async Task BearerAutorizaApenasTokenValidoERevogaNoLogout()
    {
        using var ambiente = new AmbienteDeCadastro();
        using var cliente = ambiente.CreateClient();
        var resposta = await Enviar(cliente, "../sessao/bearer", new { email = "analista@example.com", senha = "Agenda-N2!2026" });
        var token = (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("access_token").GetString();
        cliente.DefaultRequestHeaders.Authorization = new("Bearer", token + "adulterado");
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/contatos")).StatusCode);
        cliente.DefaultRequestHeaders.Authorization = new("Bearer", token);
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/api/contatos")).StatusCode);
        var renovacao = await cliente.PostAsync("/api/sessao/renovar", null);
        Assert.Equal(HttpStatusCode.OK, renovacao.StatusCode);
        var renovado = (await renovacao.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("access_token").GetString();
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/contatos")).StatusCode);
        cliente.DefaultRequestHeaders.Authorization = new("Bearer", renovado);
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/api/contatos")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await cliente.PostAsync("/api/sessao/sair", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/contatos")).StatusCode);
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

        public Task EnviarRecuperacaoAsync(string destinatario, string token, CancellationToken cancelamento) =>
            EnviarVerificacaoAsync(destinatario, token, cancelamento);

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
