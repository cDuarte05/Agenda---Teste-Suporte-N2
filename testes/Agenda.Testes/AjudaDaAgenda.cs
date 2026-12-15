using System.Net;
using System.Net.Http.Json;
using Agenda.Api.Ajuda;
using Agenda.Api.Contatos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace Agenda.Testes;

public sealed class AjudaDaAgenda
{
    [Theory]
    [InlineData("Falha EMAIL_INDISPONIVEL", "kb-003")]
    [InlineData("Meu link de cadastro expirou", "kb-002")]
    [InlineData("Telefone inválido e DDI", "kb-004")]
    public void EncontrarArtigoEmPortugues(string pergunta, string id)
    {
        var fonte = Assert.Single(new BaseDeSuporte().Buscar(pergunta).Take(1));
        Assert.StartsWith(id, fonte.Id);
    }

    [Theory]
    [InlineData(false, HttpStatusCode.OK, "kb-002-link-expirado-1", "artigos")]
    [InlineData(true, HttpStatusCode.TooManyRequests, "kb-002-link-expirado-1", "artigos")]
    [InlineData(true, HttpStatusCode.OK, "fonte-inventada", "artigos")]
    [InlineData(true, HttpStatusCode.OK, "kb-002-link-expirado-1", "gerado")]
    public async Task SintetizarSomenteComFontesValidas(bool habilitada, HttpStatusCode status, string id, string modo)
    {
        var chamadas = 0;
        using var transporte = new TransporteDeTeste(async pedido =>
        {
            chamadas++;
            Assert.Equal("Bearer", pedido.Headers.Authorization?.Scheme);
            Assert.DoesNotContain("Zeltrano", await pedido.Content!.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
            var corpo = await pedido.Content.ReadAsStringAsync();
            Assert.DoesNotContain("pessoa@example.com", corpo);
            Assert.DoesNotContain("11987654321", corpo);
            return new HttpResponseMessage(status)
            {
                Content = JsonContent.Create(new
                {
                    choices = new[] { new { message = new { content = $$"""{"resposta":"Solicite um novo link.","fontes":["{{id}}"]}""" } } }
                })
            };
        });
        var ajuda = CriarAjuda(transporte, habilitada);
        var resultado = (await ajuda.Consultar(new ConsultaDeAjuda("Meu link de cadastro expirou, Zeltrano, pessoa@example.com, 11987654321"), default)).Value!;

        Assert.Equal(modo, resultado.Modo);
        Assert.Equal(habilitada ? 1 : 0, chamadas);
        Assert.StartsWith("kb-002", resultado.Fontes[0].Id);
        if (modo == "gerado") Assert.Equal(id, Assert.Single(resultado.Fontes).Id);
    }

    [Fact]
    public async Task TempoLimiteDaGroqPreservaOsArtigos()
    {
        using var transporte = new TransporteDeTeste(_ =>
            Task.FromException<HttpResponseMessage>(new TaskCanceledException("Tempo limite simulado.")));
        var ajuda = CriarAjuda(transporte, true);
        var resultado = (await ajuda.Consultar(new ConsultaDeAjuda("Meu link de cadastro expirou"), default)).Value!;
        Assert.Equal("artigos", resultado.Modo);
        Assert.StartsWith("kb-002", resultado.Fontes[0].Id);
    }

    [Fact]
    public async Task EvitarProvedorEmPerguntasSemFonte()
    {
        using var transporte = new TransporteDeTeste(_ => throw new InvalidOperationException("Não deve chamar a Groq."));
        var ajuda = CriarAjuda(transporte, true);
        Assert.Equal("sem-fontes", (await ajuda.Consultar(new ConsultaDeAjuda("Qual é a capital do Canadá?"), default)).Value?.Modo);
    }

    [Fact]
    public void ExtrairRascunhoComNomeAcentuadoETelefoneInternacional()
    {
        var dados = new RascunhoDeContatoController().Extrair(
            new FraseDeContato("Adicione o contato")).Result;
        Assert.IsType<BadRequestObjectResult>(dados);
        var resultado = new RascunhoDeContatoController().Extrair(
            new FraseDeContato("Adicione contato chamado João Silva com número +351 912 345 678 e e-mail joao@example.com"));
        Assert.Equal(new RascunhoDeContato("João Silva", "joao@example.com", "+351 912 345 678"), resultado.Value);
    }

    private static AjudaController CriarAjuda(HttpMessageHandler transporte, bool habilitada)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            { ["GROQ_API_KEY"] = habilitada ? "chave-de-teste" : null }).Build();
        var cliente = new HttpClient(transporte, disposeHandler: false);
        var baseDeSuporte = new BaseDeSuporte();
        var indice = new IndiceSemantico(baseDeSuporte, Moq.Mock.Of<IEmbeddingsDeSuporte>(), config,
            TimeProvider.System, NullLogger<IndiceSemantico>.Instance);
        return new AjudaController(baseDeSuporte, new RecuperadorDeSuporte(baseDeSuporte, indice),
            new SintetizadorGroq(cliente, config, NullLogger<SintetizadorGroq>.Instance),
            NullLogger<AjudaController>.Instance);
    }

    private sealed class TransporteDeTeste(Func<HttpRequestMessage, Task<HttpResponseMessage>> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage pedido, CancellationToken cancelamento) =>
            responder(pedido);
    }
}
