using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Agenda.Api.Contatos;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;

namespace Agenda.Testes;

public sealed class FluxoDeContatos
{
    private const string Rota = "/api/contatos";
    private static readonly DadosContato Ana = new("Ana Lima", "ana@example.com", "(11) 98765-4321");

    [Fact]
    public async Task CriarContatoIndicaOrigemHttpsMesmoComRequisicaoHttpInterna()
    {
        using var banco = new AgendaDeTeste("https://agenda.example.com");
        using var cliente = await banco.EntrarAsync();
        using var criacao = await cliente.PostAsJsonAsync(Rota, Ana);
        Assert.Equal(HttpStatusCode.Created, criacao.StatusCode);
        var contato = await criacao.Content.ReadFromJsonAsync<ContatoDto>();
        Assert.Equal($"https://agenda.example.com{Rota}/{contato!.Id}", criacao.Headers.Location?.AbsoluteUri);
    }

    [Fact]
    public async Task CadastrarBuscarEditarEExcluir()
    {
        using var banco = new AgendaDeTeste();
        using var cliente = await banco.EntrarAsync();
        using var criacao = await cliente.PostAsJsonAsync(Rota, Ana);
        Assert.Equal(HttpStatusCode.Created, criacao.StatusCode);
        var contato = await criacao.Content.ReadFromJsonAsync<ContatoDto>();
        Assert.Equal("+5511987654321", contato!.Telefone);
        var busca = await cliente.GetFromJsonAsync<PaginaDeContatos>(Rota + "?busca=ana");
        Assert.Equal(contato, Assert.Single(busca!.Itens));
        var rotaDoContato = criacao.Headers.Location!;
        using var edicao = await cliente.PutAsJsonAsync(rotaDoContato, Ana with { Nome = "Ana Santos" });
        Assert.Equal(HttpStatusCode.OK, edicao.StatusCode);
        Assert.Equal("Ana Santos", (await cliente.GetFromJsonAsync<ContatoDto>(rotaDoContato))!.Nome);
        Assert.Equal(HttpStatusCode.NoContent, (await cliente.DeleteAsync(rotaDoContato)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await cliente.GetAsync(rotaDoContato)).StatusCode);
    }

    [Fact]
    public async Task ConcorrenciaMantemUmUnicoContatoPorEmail()
    {
        using var banco = new AgendaDeTeste();
        using var cliente = await banco.EntrarAsync();
        var respostas = await Task.WhenAll(cliente.PostAsJsonAsync(Rota, Ana),
            cliente.PostAsJsonAsync(Rota, Ana with { Email = " ANA@EXAMPLE.COM " }));
        Assert.Single(respostas, resposta => resposta.StatusCode == HttpStatusCode.Created);
        var conflito = Assert.Single(respostas, resposta => resposta.StatusCode == HttpStatusCode.Conflict);
        var problema = await conflito.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("EMAIL_JA_CADASTRADO", problema.GetProperty("codigo").GetString());
        Assert.False(string.IsNullOrEmpty(problema.GetProperty("traceId").GetString()));
        Assert.Single((await cliente.GetFromJsonAsync<PaginaDeContatos>(Rota))!.Itens);
    }

    [Fact]
    public async Task OutraContaNaoPodeAcessarUmContato()
    {
        using var banco = new AgendaDeTeste();
        using var analista = await banco.EntrarAsync();
        using var revisor = await banco.EntrarAsync("revisor@example.com");
        using var criacao = await analista.PostAsJsonAsync(Rota, Ana);
        Assert.Equal(HttpStatusCode.Created, criacao.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await revisor.GetAsync(criacao.Headers.Location)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await revisor.PutAsJsonAsync(criacao.Headers.Location, Ana)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await revisor.DeleteAsync(criacao.Headers.Location)).StatusCode);
        Assert.Empty((await revisor.GetFromJsonAsync<PaginaDeContatos>(Rota))!.Itens);
        Assert.Equal(HttpStatusCode.Created, (await revisor.PostAsJsonAsync(Rota, Ana)).StatusCode);
    }

    [Fact]
    public async Task ExigirSessaoAntiforgeryEEntradaValida()
    {
        using var banco = new AgendaDeTeste();
        using var anonimo = banco.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync(Rota)).StatusCode);

        using var cliente = await banco.EntrarAsync();
        using var invalida = await cliente.PostAsJsonAsync(Rota, Ana with { Telefone = "111" });
        Assert.Equal(HttpStatusCode.BadRequest, invalida.StatusCode);
        var problema = await invalida.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problema.GetProperty("errors").TryGetProperty("telefone", out _));

        cliente.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        Assert.Equal(HttpStatusCode.BadRequest, (await cliente.PostAsJsonAsync(Rota, Ana)).StatusCode);
    }

    [Fact]
    public async Task RestaurarPreferenciasEImpedirAcessoAMidiaDeOutraConta()
    {
        using var banco = new AgendaDeTeste();
        using var analista = await banco.EntrarAsync();
        using var revisor = await banco.EntrarAsync("revisor@example.com");
        var detalhes = new { nome = "Analista N2", paisTelefone = "PT", numeroNacional = "912345678" };
        Assert.Equal(HttpStatusCode.NoContent, (await analista.PutAsJsonAsync("/api/perfil", detalhes)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await analista.PutAsJsonAsync("/api/perfil/preferencias",
            new { tema = "escuro", papelDeParede = "aurora" })).StatusCode);

        using var desenho = new SkiaSharp.SKBitmap(32, 32);
        desenho.Erase(SkiaSharp.SKColors.SeaGreen);
        using var jpeg = desenho.Encode(SkiaSharp.SKEncodedImageFormat.Jpeg, 75);
        using var formulario = new MultipartFormDataContent();
        formulario.Add(new ByteArrayContent(jpeg.ToArray()), "arquivo", "foto.jpg");
        using var envio = await analista.PutAsync("/api/perfil/avatar", formulario);
        Assert.Equal(HttpStatusCode.OK, envio.StatusCode);
        var id = (await envio.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.NotFound, (await revisor.GetAsync($"/api/midias/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await analista.PostAsync("/api/sessao/sair", null)).StatusCode);

        using var retorno = await banco.EntrarAsync();
        var perfil = await retorno.GetFromJsonAsync<JsonElement>("/api/perfil");
        Assert.Equal("Analista N2", perfil.GetProperty("nome").GetString());
        Assert.Equal("+351912345678", perfil.GetProperty("telefone").GetString());
        Assert.Equal("aurora", (await retorno.GetFromJsonAsync<JsonElement>("/api/perfil/preferencias")).GetProperty("papelDeParede").GetString());
        Assert.Equal("padrao", (await revisor.GetFromJsonAsync<JsonElement>("/api/perfil/preferencias")).GetProperty("papelDeParede").GetString());
        Assert.Equal(HttpStatusCode.OK, (await retorno.GetAsync($"/api/midias/{id}")).StatusCode);

        using var invalido = new MultipartFormDataContent();
        invalido.Add(new ByteArrayContent([0, 1, 2, 3]), "arquivo", "falso.jpg");
        Assert.Equal(HttpStatusCode.BadRequest, (await retorno.PutAsync("/api/perfil/avatar", invalido)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await retorno.GetAsync($"/api/midias/{id}")).StatusCode);
    }

    private sealed class AgendaDeTeste(string? origemPublica = null) : WebApplicationFactory<Program>
    {
        private readonly string caminho = Path.Combine(Path.GetTempPath(), $"agenda-{Guid.NewGuid():N}.db");

        protected override void ConfigureWebHost(IWebHostBuilder construtor)
        {
            construtor.UseSetting("Demonstracao", "true");
            if (origemPublica is not null) construtor.UseSetting("APP_BASE_URL", origemPublica);
            construtor.UseSetting("ConnectionStrings:Agenda", $"Data Source={caminho};Pooling=False");
        }

        internal async Task<HttpClient> EntrarAsync(string email = "analista@example.com")
        {
            var cliente = CreateClient();
            await PrepararTokenAsync(cliente);
            using var resposta = await cliente.PostAsJsonAsync("/api/sessao/entrar",
                new { email, senha = "Agenda-N2!2026" });
            Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
            await PrepararTokenAsync(cliente);
            return cliente;
        }

        private static async Task PrepararTokenAsync(HttpClient cliente)
        {
            var resposta = await cliente.GetFromJsonAsync<JsonElement>("/api/sessao/token");
            cliente.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
            cliente.DefaultRequestHeaders.Add("X-CSRF-TOKEN", resposta.GetProperty("token").GetString());
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) File.Delete(caminho);
        }
    }
}
