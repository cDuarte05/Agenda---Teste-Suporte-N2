using System.Net;
using System.Net.Http.Json;
using Agenda.Api.Ajuda;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit.Abstractions;

namespace Agenda.Testes;

public sealed class RecuperacaoRag(ITestOutputHelper saida)
{
    private static readonly (string Pergunta, string Artigo)[] Repertorio =
    [
        ("EMAIL_JA_CADASTRADO", "kb-001"),
        ("Por que dá conflito quando uso maiúsculas?", "kb-001"),
        ("O link de cadastro venceu", "kb-002"),
        ("Estou esperando e a mensagem sumiu", "kb-003"),
        ("Qual é o prefixo do exterior?", "kb-004"),
        ("O login desconectou", "kb-005"),
        ("Esqueci a senha e preciso redefinir", "kb-006"),
        ("Quero personalizar o fundo", "kb-007")
    ];

    private static readonly (string Pergunta, string Artigo)[] ParafrasesCurtas =
    [
        ("Tá dando duplicidade", "kb-001"),
        ("A mensagem sumiu", "kb-003"),
        ("O que é esse prefixo?", "kb-004"),
        ("Quero personalizar", "kb-007")
    ];

    [Fact]
    public async Task CodigoExatoTemPrioridadeEEvitaChamadasExternas()
    {
        var baseDeSuporte = new BaseDeSuporte();
        var provedor = new Mock<IEmbeddingsDeSuporte>(MockBehavior.Strict);
        var recuperador = Criar(baseDeSuporte, provedor.Object);
        var (fontes, modo) = await recuperador.Buscar("REGISTRO_TOKEN_INVALIDO, telefone e DDI", default);
        Assert.Equal("codigo", modo);
        Assert.NotEmpty(fontes);
        Assert.All(fontes, fonte => Assert.StartsWith("kb-002", fonte.Id));
    }

    [Fact]
    public async Task GeminiResgataParafraseEMantemDadosPessoaisForaDaConsulta()
    {
        var baseDeSuporte = new BaseDeSuporte();
        var provedor = new Mock<IEmbeddingsDeSuporte>(MockBehavior.Strict);
        provedor.SetupGet(p => p.Disponivel).Returns(true);
        provedor.Setup(p => p.Indexar(baseDeSuporte.Fontes, default))
            .ReturnsAsync(baseDeSuporte.Fontes.Select(fonte => Vetor(fonte.Id.StartsWith("kb-004") ? 0 : 1)).ToArray());
        provedor.Setup(p => p.Consultar("prefixo", default)).ReturnsAsync(Vetor(0));
        var recuperador = Criar(baseDeSuporte, provedor.Object);
        Assert.Empty(baseDeSuporte.Buscar("prefixo"));
        var (fontes, modo) = await recuperador.Buscar("prefixo Maria prefixo@exemplo.com 11987654321", default);

        Assert.Equal("hibrida", modo);
        Assert.Equal(2, fontes.Count);
        Assert.All(fontes, fonte => Assert.StartsWith("kb-004", fonte.Id));
        await recuperador.Buscar("prefixo", default);
        provedor.Verify(p => p.Indexar(baseDeSuporte.Fontes, default), Times.Once);
    }

    [Fact]
    public async Task ProvedorFalhaSemInterromperBuscaEReutilizaPeriodoDeEspera()
    {
        var baseDeSuporte = new BaseDeSuporte();
        var provedor = new Mock<IEmbeddingsDeSuporte>(MockBehavior.Strict);
        provedor.SetupGet(p => p.Disponivel).Returns(true);
        provedor.Setup(p => p.Indexar(baseDeSuporte.Fontes, default)).ReturnsAsync((float[][]?)null);
        var recuperador = Criar(baseDeSuporte, provedor.Object);
        for (var i = 0; i < 2; i++)
        {
            var (fontes, modo) = await recuperador.Buscar("Meu link de cadastro expirou", default);
            Assert.Equal("textual", modo);
            Assert.StartsWith("kb-002", fontes[0].Id);
        }
        provedor.Verify(p => p.Indexar(baseDeSuporte.Fontes, default), Times.Once);
    }

    [Fact]
    public async Task GeminiUsaCabecalhoSeguroEInterpretaFormatoDeLoteEConsulta()
    {
        var baseDeSuporte = new BaseDeSuporte();
        var chamadas = 0;
        using var transporte = new Transporte(async pedido =>
        {
            chamadas++;
            Assert.Equal("chave-ficticia", Assert.Single(pedido.Headers.GetValues("x-goog-api-key")));
            Assert.Equal("", pedido.RequestUri!.Query);
            var json = await pedido.Content!.ReadAsStringAsync();
            if (pedido.RequestUri.AbsolutePath.EndsWith(":batchEmbedContents"))
            {
                Assert.Contains("outputDimensionality", json);
                Assert.Contains("title: KB-001", json);
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new { embeddings = new[] { new { values = Vetor(0) } } })
                };
            }
            Assert.EndsWith(":embedContent", pedido.RequestUri.AbsolutePath);
            Assert.Contains("task: search result | query: prefixo", json);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { embedding = new { values = Vetor(1) } })
            };
        });
        var fabrica = new Mock<IHttpClientFactory>();
        fabrica.Setup(f => f.CreateClient("Gemini"))
            .Returns(() => new HttpClient(transporte, disposeHandler: false));
        var gemini = new EmbeddingsGemini(fabrica.Object,
            new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["GEMINI_API_KEY"] = "chave-ficticia" }).Build(),
            NullLogger<EmbeddingsGemini>.Instance);
        Assert.Single((await gemini.Indexar(baseDeSuporte.Fontes.Take(1).ToArray(), default))!);
        Assert.Equal(1f, (await gemini.Consultar("prefixo", default))![1]);
        Assert.Equal(2, chamadas);
    }

    [Fact]
    public async Task IndiceVersionadoPodeSerReaproveitadoAposNovaInstancia()
    {
        var diretorio = Directory.CreateTempSubdirectory("agenda-rag-");
        try
        {
            var baseDeSuporte = new BaseDeSuporte();
            var cfg = new ConfigurationBuilder().AddInMemoryCollection(
                new Dictionary<string, string?> { ["RAG_DIRETORIO_INDICE"] = diretorio.FullName }).Build();
            var embeddings = new Mock<IEmbeddingsDeSuporte>();
            embeddings.SetupGet(p => p.Disponivel).Returns(true);
            embeddings.Setup(p => p.Indexar(baseDeSuporte.Fontes, default))
                .ReturnsAsync(baseDeSuporte.Fontes.Select(_ => Vetor(0)).ToArray());
            embeddings.Setup(p => p.Consultar("prefixo", default)).ReturnsAsync(Vetor(0));
            await Criar(baseDeSuporte, embeddings.Object, cfg).Buscar("prefixo", default);
            await Criar(baseDeSuporte, embeddings.Object, cfg).Buscar("prefixo", default);
            Assert.Single(diretorio.GetFiles("suporte-*.json"));
            embeddings.Verify(p => p.Indexar(baseDeSuporte.Fontes, default), Times.Once);
        }
        finally
        {
            foreach (var arquivo in diretorio.GetFiles()) arquivo.Delete();
            diretorio.Delete();
        }
    }

    [Fact]
    public void AvaliarBaseTextualComPerguntasDeSuporte()
    {
        var baseDeSuporte = new BaseDeSuporte();
        foreach (var (pergunta, artigo) in Repertorio)
            Assert.Contains(baseDeSuporte.Buscar(pergunta), fonte => fonte.Id.StartsWith(artigo));
    }

    [AvaliacaoGemini]
    public async Task CompararRecuperacaoComGeminiReal()
    {
        var configuracao = new ConfigurationBuilder().AddEnvironmentVariables().Build();
        var fabrica = new FabricaGemini();
        var provedor = new EmbeddingsGemini(fabrica, configuracao, NullLogger<EmbeddingsGemini>.Instance);
        var baseDeSuporte = new BaseDeSuporte();
        var recuperador = Criar(baseDeSuporte, provedor, configuracao);
        var textual = 0;
        var hibrida = 0;
        var chamadasHibridas = 0;
        var avaliacoes = Repertorio.Concat(ParafrasesCurtas).ToArray();
        foreach (var (pergunta, artigo) in avaliacoes)
        {
            var controle = baseDeSuporte.Buscar(pergunta).Any(fonte => fonte.Id.StartsWith(artigo));
            var (fontes, modo) = await recuperador.Buscar(pergunta, default);
            var acerto = fontes.Any(fonte => fonte.Id.StartsWith(artigo));
            if (controle) textual++;
            if (acerto) hibrida++;
            if (modo == "hibrida") chamadasHibridas++;
            saida.WriteLine($"{artigo} | textual={controle} | {modo}={acerto}");
        }
        Assert.True(chamadasHibridas > 0, "Nenhuma consulta usou embeddings externos válidos. Confira a chave e a cota.");
        saida.WriteLine($"Recall@3 textual: {textual}/{avaliacoes.Length}; com Gemini: {hibrida}/{avaliacoes.Length}.");
        var (foraDoEscopo, _) = await recuperador.Buscar("Qual é a capital do Canadá?", default);
        Assert.Empty(foraDoEscopo);
    }

    private static RecuperadorDeSuporte Criar(BaseDeSuporte baseDeSuporte, IEmbeddingsDeSuporte provedor,
        IConfiguration? configuracao = null) => new(baseDeSuporte,
        new IndiceSemantico(baseDeSuporte, provedor, configuracao ?? new ConfigurationBuilder().Build(),
            TimeProvider.System, NullLogger<IndiceSemantico>.Instance));

    private static float[] Vetor(int posicao)
    {
        var vetor = new float[EmbeddingsGemini.Dimensoes];
        vetor[posicao] = 1;
        return vetor;
    }

    private sealed class AvaliacaoGeminiAttribute : FactAttribute
    {
        public AvaliacaoGeminiAttribute()
        {
            if (Environment.GetEnvironmentVariable("RAG_AVALIAR_GEMINI") != "1" ||
                string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("GEMINI_API_KEY")))
                Skip = "Requer RAG_AVALIAR_GEMINI=1 e GEMINI_API_KEY.";
        }
    }

    private sealed class FabricaGemini : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new() { Timeout = TimeSpan.FromSeconds(8) };
    }

    private sealed class Transporte(Func<HttpRequestMessage, Task<HttpResponseMessage>> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            responder(request);
    }

}
